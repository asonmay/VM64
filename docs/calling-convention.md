# Stack64 Calling Convention

**Version:** 0.1 (draft)
**Applies to:** ISA v0.1 (see [isa.md](isa.md))

The ISA defines what the hardware does. The calling convention is a **software agreement** on top of it: how functions pass arguments, return values, and share registers. The CPU doesn't enforce it, but all code follows it: hand-written assembly, compiler output, and the OS. That way any function can call any other function.

---

## 1. Registers

| Register | Role | Saved by |
| --- | --- | --- |
| `r0` | Always zero (hardware) | — |
| `r1`–`r6` | Arguments 1–6. `r1` = return value, `r2` = second return value | Caller |
| `r7`–`r9` | Temporaries | Caller |
| `r10`–`r13` | Saved registers. `r13` is the frame pointer when a function uses one (§6) | Callee |
| `r14` / `lr` | Return address (set by `call` / `callr`) | Callee* |
| `r15` / `sp` | Stack pointer | Callee |

\* A function that makes any call overwrites `lr`, so it must save `lr` first and restore it before `ret`.

Assembly uses plain register names (`r1`–`r13`). `lr` and `sp` are the only aliases, for `r14` and `r15`.

### Caller-saved vs callee-saved

- **Caller-saved** (`r1`–`r9`): a called function may overwrite these freely. If the caller needs a value after a call, the **caller** must save it (or keep it in a callee-saved register).
- **Callee-saved** (`r10`–`r13`, `lr`, `sp`): a called function must leave these as it found them. If it wants to use one, the **callee** saves the old value in its prologue and restores it in its epilogue.

**Rule of thumb:** short-lived values go in `r1`–`r9`. Values that must survive a call go in `r10`–`r13`.

---

## 2. Arguments

- The first 6 integer/pointer arguments go in `r1`–`r6`, in order.
- Arguments 7 and up go **on the stack**. At the moment of the `call`, argument 7 is at `[sp+0]`, argument 8 at `[sp+8]`, and so on (8 bytes each). The caller allocates this space and keeps `sp` 16-byte aligned.
- Values smaller than 64 bits are passed in a full register. Their upper bits are undefined, so the callee shouldn't rely on them.

## 3. Return Values

- A single return value goes in `r1`.
- A second 64-bit value (e.g. a 128-bit result or a pair) goes in `r2`.

---

## 4. The Stack

- The stack **grows downward** (toward lower addresses).
- `sp` points at the **last item stored** (the lowest used address).
- `sp` must be **16-byte aligned** at every `call`. Frame sizes are therefore always multiples of 16, so a frame may include unused padding.
- On return, `sp` must be exactly what it was before the call.
- The initial `sp` value is set by the VM/loader (Open: top of memory).

### Frame layout

```
higher addresses
   ┌──────────────────────────┐
   │ caller's frame           │
   │ stack args 7, 8, …       │ ← caller's sp at the call
   ├──────────────────────────┤
   │ saved lr                 │
   │ saved r10–r13 (as used)  │
   │ locals / spills          │
   │ padding (to 16 bytes)    │ ← sp inside the callee
   └──────────────────────────┘
lower addresses
```

Inside the callee, after a prologue that allocates `N` bytes, stack argument 7 is at `[sp+N]`.

---

## 5. Prologue, Epilogue, and Leaf Functions

A function that saves registers does it in a **prologue** at the start and undoes it in reverse in an **epilogue** before `ret`.

### Leaf function (calls nothing)

A leaf function that uses only `r1`–`r9` needs no prologue or epilogue. It doesn't touch memory at all.

```csharp
long Square(long x) => x * x;
```
```
Square:
  mul  r1, r1, r1
  ret
```

### Non-leaf function

```csharp
long SumSquares(long a, long b) => Square(a) + Square(b);
```

`b` and the first result must survive calls, so they go in callee-saved registers. The function also calls other functions, so it saves `lr`.

```
SumSquares:
  // prologue: 3 values × 8 bytes = 24, rounded up to 32 for alignment
  addi sp, sp, -32
  st64 lr,  [sp+16]
  st64 r10, [sp+8]
  st64 r11, [sp+0]

  mov  r10, r2          // r10 = b         (survives calls)
  call Square           // r1  = a*a
  mov  r11, r1          // r11 = a*a       (survives calls)
  mov  r1, r10
  call Square           // r1  = b*b
  add  r1, r1, r11      // return a*a + b*b

  // epilogue: reverse order
  ld64 r11, [sp+0]
  ld64 r10, [sp+8]
  ld64 lr,  [sp+16]
  addi sp, sp, 32
  ret
```

---

## 6. Frame Pointer (Optional)

A function **may** use `r13` as a frame pointer. A frame pointer stays fixed for the whole function (unlike `sp`) and lets a debugger walk the call stack. Functions that don't use one can use `r13` as an ordinary saved register.

When a function uses a frame pointer, it must store the caller's `r13` and its own `lr` as a pair, with `r13` pointing at them:

```
  addi sp, sp, -16
  st64 lr,  [sp+8]
  st64 r13, [sp+0]
  mov  r13, sp          // r13 → [old r13, saved lr]
  ...
  ld64 r13, [sp+0]
  ld64 lr,  [sp+8]
  addi sp, sp, 16
  ret
```

With this layout, `[r13+0]` is the previous frame pointer and `[r13+8]` is the return address. Following the `r13` chain gives a stack trace, as long as every function on the chain uses a frame pointer.

---

## 7. More Than 6 Arguments

```csharp
long Sum7(long a, long b, long c, long d, long e, long f, long g) => ...;
```
```
// caller: args 1–6 in r1–r6, arg 7 on the stack
  addi sp, sp, -16      // 8 bytes needed, 16 for alignment
  st64 r7, [sp+0]       // argument 7
  call Sum7
  addi sp, sp, 16       // caller frees the space

// callee (leaf, no frame): argument 7 is at [sp+0]
Sum7:
  ld64 r7, [sp+0]
  ...
```

---

## 8. System Calls

`sys` follows the same convention: arguments in `r1`–`r6` and the result in `r1`. A `sys` may overwrite caller-saved registers (`r1`–`r9`) and leaves callee-saved registers unchanged. See [isa.md §7](isa.md#7-system-calls-proposed) for the service list.

---

## 9. Checklist

- [ ] Arguments in `r1`–`r6`, with extras on the stack starting at `[sp+0]`.
- [ ] Return value in `r1` (and `r2`).
- [ ] Need a value after a call? Keep it in `r10`–`r13` or save it.
- [ ] Use `r10`–`r13`? Save them in the prologue and restore them in the epilogue.
- [ ] Make a call? Save `lr`.
- [ ] Frame size is a multiple of 16.
- [ ] `sp` is back where it started before `ret`.

---

## Open Questions

- Initial `sp` value (top of memory?) and the program's startup state
- Passing structs or values larger than 64 bits (later, with the compiler)
- Floating-point arguments (later, if floating point is added)

## Changelog

- **v0.1 draft** (2026-11-09): register roles (6 args / 3 temps / 4 saved), 16-byte stack alignment, optional frame pointer, stack arguments, system calls.

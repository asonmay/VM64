# Stack64 ISA Specification

**Version:** 0.1 (draft)
**Status:** In design. Sections are marked **Decided**, **Proposed** (suggested but not yet confirmed), or **Open** (not yet decided).

---

## 1. Overview

Stack64 is a 64-bit, register-based virtual machine with a load/store architecture and fixed-width 32-bit instructions.

| Property | Value | Status |
| --- | --- | --- |
| Register width | 64 bits | Decided |
| Instruction width | 32 bits (4 bytes), fixed | Decided |
| General-purpose registers | 16 (`r0`–`r15`) | Decided |
| Instruction alignment | 4 bytes | Decided |
| Branching model | Compare-and-branch (no flags register) | Decided |
| Call model | Link register | Decided |
| Byte order | Little-endian | Proposed |
| Memory model | Flat, byte-addressed | Proposed |

---

## 2. Registers

16 general-purpose 64-bit registers. Each register field in an instruction is 4 bits, so a register number is one hex digit.

| Register | Role | Status |
| --- | --- | --- |
| `r0` | Always reads as zero. Writes are ignored. | Decided |
| `r1`–`r13` | General purpose (calling-convention roles TBD) | Open |
| `r14` | `lr`: link register (return address) | Decided |
| `r15` | `sp`: stack pointer | Proposed |

**PC** (program counter) is a separate register. It is not one of the 16 general-purpose registers and can't be named directly in instructions.

**Why `r0` = 0:** it removes the need for several opcodes. For example:
- `mov rd, rs` → `add rd, rs, r0`
- `li rd, 5` → `addi rd, r0, 5`
- "branch if zero" → `beq rs, r0, label`

---

## 3. Instruction Encoding

All instructions are 32 bits. The opcode is always the top 8 bits, and fields are nibble-aligned, so instructions are readable in a hex dump.

### Proposed formats

```
R-type:  [op:8][rd:4][rs:4][rt:4][unused:12]    add  rd, rs, rt
I-type:  [op:8][rd:4][rs:4][imm:16]             addi rd, rs, imm  /  ld rd, [rs+imm]
B-type:  [op:8][rs:4][rt:4][offset:16]          beq  rs, rt, label
J-type:  [op:8][offset:24]                      jmp label  /  call label
```

- Branch and jump offsets are signed and measured in **instructions** (multiplied by 4 to get bytes), relative to the branch's own address (TBD: own address or next instruction).
  - B-type range: ±32K instructions (±128 KB)
  - J-type range: ±8M instructions (±32 MB)
- Immediates are sign-extended to 64 bits unless an instruction says otherwise (Open).

**Status:** Proposed.

### Opcode 0x00 = HALT (Decided)

The instruction word `0x00000000` decodes as `HALT`. If the program counter runs into zeroed memory, the VM stops instead of executing garbage.

### Opcode grouping (Proposed)

| Range | Group |
| --- | --- |
| `0x0_` | System (HALT, SYS, NOP…) |
| `0x1_` | ALU, register–register |
| `0x2_` | ALU, register–immediate |
| `0x3_` | Memory (loads/stores) |
| `0x4_` | Branches |
| `0x5_` | Jumps / calls |

---

## 4. Branching (Decided)

Stack64 uses **compare-and-branch**. There is no flags register. Each branch compares two registers and jumps if the condition holds.

| Instruction | Meaning |
| --- | --- |
| `beq rs, rt, label` | branch if `rs == rt` |
| `bne rs, rt, label` | branch if `rs != rt` |
| `blt rs, rt, label` | branch if `rs < rt` (signed) |
| `bge rs, rt, label` | branch if `rs >= rt` (signed) |
| `bltu rs, rt, label` | branch if `rs < rt` (unsigned) |
| `bgeu rs, rt, label` | branch if `rs >= rt` (unsigned) |

For a comparison result as a value:

| Instruction | Meaning |
| --- | --- |
| `slt rd, rs, rt` | `rd = (rs < rt) ? 1 : 0` (signed) |
| `sltu rd, rs, rt` | `rd = (rs < rt) ? 1 : 0` (unsigned) |

`bgt`, `ble`, etc. are **assembler pseudo-instructions** that swap the operands (e.g. `bgt a, b` → `blt b, a`).

**Why:** no hidden state, a simpler VM, and an easier compiler later.

---

## 5. Calls and Returns (Decided)

Calls use a **link register** (`r14` / `lr`).

| Instruction | Behavior |
| --- | --- |
| `call label` | `lr = PC + 4`, then jump to `label` |
| `ret` | `PC = lr` |

`call` does not touch memory. A function that calls other functions (a non-leaf function) must save `lr` on the stack before the call and restore it afterward:

```
Foo:
  subi sp, sp, 8
  st   lr, [sp+0]
  call Bar
  ld   lr, [sp+0]
  addi sp, sp, 8
  ret
```

The full rules (argument registers, return registers, caller- vs callee-saved) will be in a separate calling-convention doc. **Status:** Open.

---

## 6. Memory (Proposed)

- **Load/store architecture:** only load and store instructions access memory.
- **Address space:** flat and byte-addressed, with the size set when the VM starts (e.g. 1 MB).
- **Byte order:** little-endian.
- **Access sizes:** 8, 16, 32, and 64 bits.
  - Loads come in sign-extending and zero-extending forms (e.g. `ldb` / `ldbu`).
- **Data alignment:** Open (allow unaligned, or trap).
- **Stack:** grows downward from the top of memory (Open).

---

## 7. Large Constants (Proposed)

A 32-bit instruction can't hold a 64-bit constant, so constants are built 16 bits at a time:

| Instruction | Behavior |
| --- | --- |
| `movz rd, imm16, shift` | `rd = imm16 << shift` (all other bits zero) |
| `movk rd, imm16, shift` | replace bits `[shift, shift+16)` of `rd` with `imm16` and keep the rest |

`shift` is 0, 16, 32, or 48. A full 64-bit constant takes at most 4 instructions. The assembler provides a `li rd, imm64` pseudo-instruction that expands to the shortest sequence.

---

## 8. System (Proposed)

| Instruction | Behavior |
| --- | --- |
| `halt` | Stop the VM (opcode `0x00`, Decided) |
| `sys imm` | Trap / system call. Early uses: print a character, exit. Later: the entry point into the OS. |

---

## 9. Instruction List

**Open.** To be filled in for v0.1 (target: about 25–35 instructions).

---

## 10. Open Questions

- Exact v0.1 instruction list and opcode numbers
- Calling convention (argument/return/saved registers)
- Branch offset base: the branch's own address or PC + 4
- Data alignment rules
- Memory size and stack start location
- Multiply/divide and shifts in v0.1 or later
- Interrupts and exceptions (later version)

---

## Changelog

- **v0.1 draft** (2026-11-09): initial design choices recorded.

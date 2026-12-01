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
| Immediates | Sign-extended to 64 bits | Decided |
| Byte order | Little-endian | Decided |
| Memory model | Flat, byte-addressed, 1 MiB default RAM, null page, memory-mapped devices | Decided |
| Data alignment | Required (misaligned access traps) | Decided |

---

## 2. Registers

16 general-purpose 64-bit registers. Each register field in an instruction is 4 bits, so a register number is one hex digit.

| Register | Role | Status |
| --- | --- | --- |
| `r0` | Always reads as zero. Writes are ignored. | Decided |
| `r1`–`r13` | General purpose (software roles defined in [calling-convention.md](calling-convention.md)) | Decided |
| `r14` | `lr`: link register (return address) | Decided |
| `r15` | `sp`: stack pointer | Decided |

**PC** (program counter) is a separate register. It is not one of the 16 general-purpose registers and can't be named directly in instructions.

**Why `r0` = 0:** it removes the need for several opcodes. For example:
- `mov rd, rs` → `add rd, rs, r0`
- `nop` → `addi r0, r0, 0`
- "branch if zero" → `beq rs, r0, label`

---

## 3. Instruction Encoding

All instructions are 32 bits. The opcode is always the top 8 bits (bits 31–24), and fields are nibble-aligned, so instructions are readable in a hex dump.

### Formats (Proposed)

```
           31     24 23  20 19  16 15  12 11                 0
R-type:   [ op:8   ][ rd:4 ][ rs:4 ][ rt:4 ][    unused:12     ]
I-type:   [ op:8   ][ rd:4 ][ rs:4 ][          imm:16          ]
B-type:   [ op:8   ][ rs:4 ][ rt:4 ][        offset:16         ]
J-type:   [ op:8   ][                 offset:24                ]
```

Format-specific notes:
- **Loads:** `rd` = destination, `rs` = base address register, `imm` = byte offset. `ld64 r1, [r15+8]`.
- **Stores:** same layout as I-type, but `rd` holds the **value to store** (not a destination). `st64 r3, [r15+8]` stores r3.
- **`movz` / `movk`:** the `rs` field holds the shift amount (0–3 → shift by 0, 16, 32, 48). Other values are illegal.
- **`jr` / `callr`:** R-type, using only the `rs` field.
- **`sys`:** I-type, using only `imm` (the service number).
- Unused fields must be 0. The assembler always writes 0, and the VM traps with an illegal instruction if an unused field is nonzero (this catches encoding bugs).

### Immediates (Decided)

All 16-bit immediates are **sign-extended** to 64 bits, including the logical ones (`andi`, `ori`, `xori`). One rule for every I-type instruction. Example: `andi rd, rs, -1` keeps all bits. Masks wider than 16 bits use `li`.

Exceptions: shift-immediate amounts use only the low 6 bits (0–63), and `movz`/`movk`/`sys` treat `imm` as an unsigned 16-bit value.

### Branch and jump offsets (Decided)

Branch and jump offsets are signed and measured in **instructions** (multiplied by 4 to get bytes), relative to the **branch's own address**:

```
target = addressOfBranch + offset * 4
offset = (target - addressOfBranch) / 4     // computed by the assembler
```

An offset of 0 jumps to the branch itself, and −1 jumps to the previous instruction. (VM note: compute the target from the instruction's own address, not from an already-advanced PC.)
- B-type range: ±32K instructions (±128 KB)
- J-type range: ±8M instructions (±32 MB)

---

## 4. Opcode Map (Decided)

The **high hex digit is the group** and the **low hex digit is the instruction**. Related instructions are placed so their bits carry meaning, which simplifies decoding.

| Range | Group |
| --- | --- |
| `0x0_` | System |
| `0x1_` | ALU, register–register |
| `0x2_` | ALU, register–immediate, and constants |
| `0x3_` | Memory |
| `0x4_` | Branches |
| `0x5_` | Jumps and calls |
| `0x6_`–`0xF_` | Reserved |

Any reserved or unassigned opcode causes an **illegal instruction trap** (see §6).

### 0x0_ System

| Op | Instr | Format | Behavior |
| --- | --- | --- | --- |
| `0x00` | `halt` | — | Stop the VM. The word `0x00000000` is `halt`, so running into zeroed memory stops the VM. |
| `0x01` | `sys imm` | I | System call. `imm` = service number (see §7). |

### 0x1_ ALU, register–register (R-type)

| Op | Instr | Behavior |
| --- | --- | --- |
| `0x10` | `add rd, rs, rt` | `rd = rs + rt` |
| `0x11` | `sub rd, rs, rt` | `rd = rs - rt` |
| `0x12` | `and rd, rs, rt` | `rd = rs & rt` |
| `0x13` | `or rd, rs, rt` | `rd = rs \| rt` |
| `0x14` | `xor rd, rs, rt` | `rd = rs ^ rt` |
| `0x15` | `sll rd, rs, rt` | `rd = rs << (rt & 63)` |
| `0x16` | `srl rd, rs, rt` | `rd = rs >> (rt & 63)`, logical (fill with 0s) |
| `0x17` | `sra rd, rs, rt` | `rd = rs >> (rt & 63)`, arithmetic (copy sign bit) |
| `0x18` | `slt rd, rs, rt` | `rd = (rs < rt) ? 1 : 0`, signed |
| `0x19` | `sltu rd, rs, rt` | `rd = (rs < rt) ? 1 : 0`, unsigned |
| `0x1A` | `mul rd, rs, rt` | `rd = rs * rt` (low 64 bits) |
| `0x1B` | `div rd, rs, rt` | `rd = rs / rt`, signed. Traps if `rt == 0`. |
| `0x1C` | `divu rd, rs, rt` | `rd = rs / rt`, unsigned. Traps if `rt == 0`. |
| `0x1D` | `rem rd, rs, rt` | `rd = rs % rt`, signed. Traps if `rt == 0`. |
| `0x1E` | `remu rd, rs, rt` | `rd = rs % rt`, unsigned. Traps if `rt == 0`. |

Arithmetic wraps on overflow (no trap). The one overflowing division, `long.MinValue / -1`, also wraps: `div` returns `long.MinValue` and `rem` returns `0`. (VM note: C# throws `OverflowException` for this case, so the VM must check for it explicitly.)

### 0x2_ ALU, register–immediate (I-type)

**Pattern:** each immediate instruction's opcode = the matching register–register opcode + `0x10`.

| Op | Instr | Behavior |
| --- | --- | --- |
| `0x20` | `addi rd, rs, imm` | `rd = rs + imm` |
| `0x21` | *(reserved)* | No `subi`. Use `addi` with a negative immediate. |
| `0x22` | `andi rd, rs, imm` | `rd = rs & imm` |
| `0x23` | `ori rd, rs, imm` | `rd = rs \| imm` |
| `0x24` | `xori rd, rs, imm` | `rd = rs ^ imm` |
| `0x25` | `slli rd, rs, imm` | `rd = rs << (imm & 63)` |
| `0x26` | `srli rd, rs, imm` | `rd = rs >> (imm & 63)`, logical |
| `0x27` | `srai rd, rs, imm` | `rd = rs >> (imm & 63)`, arithmetic |
| `0x28` | `slti rd, rs, imm` | `rd = (rs < imm) ? 1 : 0`, signed |
| `0x29` | `sltiu rd, rs, imm` | `rd = (rs < imm) ? 1 : 0`, unsigned |
| `0x2E` | `movz rd, imm, shift` | `rd = imm << shift` (all other bits zero) |
| `0x2F` | `movk rd, imm, shift` | Replace bits `[shift, shift+16)` of `rd` with `imm` and keep the rest |

`0x2A`–`0x2D` are reserved. `shift` is 0, 16, 32, or 48. A full 64-bit constant takes at most 4 instructions. Use the `li` pseudo-instruction instead of writing these by hand.

### 0x3_ Memory (I-type)

| Op | Instr | Behavior |
| --- | --- | --- |
| `0x30` | `ld8 rd, [rs+imm]` | Load 8 bits, sign-extend |
| `0x31` | `ld8u rd, [rs+imm]` | Load 8 bits, zero-extend |
| `0x32` | `ld16 rd, [rs+imm]` | Load 16 bits, sign-extend |
| `0x33` | `ld16u rd, [rs+imm]` | Load 16 bits, zero-extend |
| `0x34` | `ld32 rd, [rs+imm]` | Load 32 bits, sign-extend |
| `0x35` | `ld32u rd, [rs+imm]` | Load 32 bits, zero-extend |
| `0x36` | `ld64 rd, [rs+imm]` | Load 64 bits |
| `0x38` | `st8 rd, [rs+imm]` | Store low 8 bits of `rd` |
| `0x39` | `st16 rd, [rs+imm]` | Store low 16 bits of `rd` |
| `0x3A` | `st32 rd, [rs+imm]` | Store low 32 bits of `rd` |
| `0x3B` | `st64 rd, [rs+imm]` | Store all 64 bits of `rd` |

How the opcode bits line up:
- Bit 3: 1 = store, 0 = load.
- Loads: bit 0 = unsigned, and bits 1–2 = size (0 = 8, 1 = 16, 2 = 32, 3 = 64 bits).
- Stores: bits 0–1 = size.
- So `sizeInBytes = 1 << ((op >> 1) & 3)` for loads and `1 << (op & 3)` for stores.

`0x37` and `0x3C`–`0x3F` are reserved. A load or store traps (see §6) if:
- the address is in the null page (`0x0000`–`0x0FFF`),
- any byte of the access is outside memory, or
- the address isn't a multiple of the access size (e.g. `ld64` at `0x1003`).

### 0x4_ Branches (B-type)

| Op | Instr | Branch if |
| --- | --- | --- |
| `0x40` | `beq rs, rt, label` | `rs == rt` |
| `0x41` | `bne rs, rt, label` | `rs != rt` |
| `0x42` | `blt rs, rt, label` | `rs < rt` (signed) |
| `0x43` | `bge rs, rt, label` | `rs >= rt` (signed) |
| `0x44` | `bltu rs, rt, label` | `rs < rt` (unsigned) |
| `0x45` | `bgeu rs, rt, label` | `rs >= rt` (unsigned) |

**Pattern:** bit 0 flips the condition. Each even/odd pair is an exact opposite.

**Why compare-and-branch:** no hidden flags state, a simpler VM, and an easier compiler later.

### 0x5_ Jumps and calls

| Op | Instr | Format | Behavior |
| --- | --- | --- | --- |
| `0x50` | `jmp label` | J | `PC = PC + offset*4` |
| `0x51` | `call label` | J | `lr = PC + 4`, then `PC = PC + offset*4` |
| `0x52` | `jr rs` | R | `PC = rs` |
| `0x53` | `callr rs` | R | `lr = PC + 4`, then `PC = rs` |

**Pattern:** bit 0 = also set `lr`.

`jr` and `callr` jump to an address computed at runtime, for function pointers, `switch` jump tables, and returns (`ret` = `jr lr`). Jumping to an address that isn't 4-byte aligned traps.

**Total: 49 instructions** (System 2, ALU register 15, ALU immediate + constants 11, Memory 11, Branches 6, Jumps 4).

---

## 5. Calls and Returns (Decided)

Calls use a **link register** (`r14` / `lr`). `call` saves the return address in `lr` and doesn't touch memory. `ret` (a pseudo-instruction for `jr lr`) jumps back.

A function that calls other functions (a non-leaf function) must save `lr` on the stack before the call and restore it afterward:

```
Foo:
  addi sp, sp, -8
  st64 lr, [sp+0]
  call Bar
  ld64 lr, [sp+0]
  addi sp, sp, 8
  ret
```

The full rules (argument registers, return registers, caller- vs callee-saved, stack alignment) are in [calling-convention.md](calling-convention.md).

---

## 6. Traps (Decided for v0.1)

A **trap** stops the VM with an error: the cause and the PC of the faulting instruction. There is no OS in v0.1, so traps aren't recoverable. Later versions will route traps to an OS handler.

| Cause | When |
| --- | --- |
| Illegal instruction | Reserved/unassigned opcode, an illegal field value (e.g. `movz` shift > 3), or a nonzero unused field |
| Divide by zero | `div`, `divu`, `rem`, `remu` with `rt == 0` |
| Null access | Load or store in the null page (`0x0000`–`0x0FFF`) |
| Memory out of bounds | Load or store outside RAM and every device, or an instruction fetch outside RAM (code can't run from a device) |
| Null fetch | Instruction fetch from the null page (e.g. `ret` from the top level, where `lr` = 0) |
| Misaligned access | Load/store address not a multiple of its size |
| Misaligned jump | `jr`/`callr` to an address that isn't a multiple of 4 |
| Unknown system call | `sys` with an unassigned service number |

---

## 7. System Calls (Decided)

`sys imm` asks the VM (and later, the OS) to do something a program can't do on its own, such as I/O or exiting. `imm` selects the service. Arguments and results follow the [calling convention](calling-convention.md): arguments in `r1`–`r6`, result in `r1`.

| `imm` | Service | Arguments | Result |
| --- | --- | --- | --- |
| 0 | exit | `r1` = exit code | — (VM stops) |
| 1 | print char | `r1` = character (low 8 bits) | — |
| 2 | print integer | `r1` = signed 64-bit value | — |
| 3 | read char | — | `r1` = character, or −1 at end of input. Waits if no character has arrived yet. |
| 4 | print string | `r1` = address, `r2` = length in bytes | — |
| 16 | frame | — | — (the program pauses until the next screen refresh) |
| 17 | poll char | — | `r1` = character, or −1 if none is ready. Never waits. |

- An unassigned service number traps (see §6).
- `halt` and `sys 0` both stop the VM. `exit` also reports an exit code.

- Services 16–31 are reserved for the screen and input.

### Waiting and frames

The host (the CLI or the web UI) runs the machine in slices instead of all at once, so a web page never freezes. Two services end a slice early:

- **`sys 16` (frame):** the program says "I finished drawing a frame". The VM stops the slice after this instruction, and the host shows the screen and continues at the next refresh (about 60 times a second in the web UI). Animations use this to run at a steady speed. The CLI has no screen, so it keeps running right away.
- **`sys 3` (read char) with no input yet:** the VM stops the slice *without* finishing the instruction, so `pc` stays on the `sys`. When the host runs the machine again, the `sys 3` runs again and gets the character. Input that has ended still returns −1.

`sys 17` (poll char) is for games: it never waits, so a game loop can keep drawing while no key is pressed. In the CLI, the terminal only delivers input after Enter, so poll char waits there like read char.

---

## 8. Memory (Decided)

- **Load/store architecture:** only load and store instructions access memory.
- **Address space:** flat and byte-addressed. Size is set when the VM starts: **1 MiB by default**, configurable, and must be a multiple of 4 KB.
- **Byte order:** little-endian. The lowest byte is stored at the lowest address, for both data and instruction words.
- **Data alignment:** required. An N-byte access must be at an address divisible by N, or it traps. (This can be relaxed later without breaking programs. Tightening it later couldn't be done safely.)

### Layout

```
0x00000000 ┌───────────────────┐
           │ null page (4 KB)  │ ← any load/store here traps
0x00001000 ├───────────────────┤
           │ program code+data │ ← loaded here, PC starts here
           ├───────────────────┤
           │ (free; heap later)│
           │         ↑         │
           │       stack       │ ← grows down
memSize    └───────────────────┘ ← sp starts here
           │  (nothing: traps) │
0xF0000000 ┌───────────────────┐
           │ devices (screen)  │ ← memory-mapped I/O, see Devices
           └───────────────────┘
```

- **Null page:** `0x0000`–`0x0FFF`. Loads, stores, **and instruction fetches** here trap, which catches null-pointer bugs and bad jumps.
- **Program:** loaded at `0x1000`.
- **Stack:** `sp` starts at `memSize` (16-byte aligned) and grows down.

### Devices

Devices are **memory-mapped**: a device owns a range of addresses, and ordinary loads and stores to that range talk to the device instead of RAM. No special instructions are needed. Device addresses start at `0xF0000000`, which RAM can never reach (memory size is at most 2 GiB).

- Alignment works the same as RAM: an N-byte access must be N-aligned or it traps.
- Any access that doesn't fall entirely inside RAM or one device traps with *memory out of bounds*.
- Instructions can't be fetched from a device (that also traps with *memory out of bounds*).
- Multi-byte accesses are little-endian, like RAM. For example, `st64` writes 8 pixels at once.

#### Screen (`0xF0000000`)

A framebuffer: one byte per pixel, rows top to bottom, each row left to right. The default size is **128×128**. The host can choose another size, so programs should read the size registers instead of assuming 128.

| Address | Size | Access | Contents |
| --- | --- | --- | --- |
| `0xF0000000` | 4 bytes | read-only | width in pixels |
| `0xF0000004` | 4 bytes | read-only | height in pixels |
| `0xF0000008`–`0xF0000FFF` | | read-only | reserved, reads as 0 |
| `0xF0001000` | width × height bytes | read/write | the pixels |

- **Pixel (x, y)** is at `0xF0001000 + y × width + x`.
- Writes to the read-only area are ignored.
- **Colors are RGB332:** each byte is `rrrgggbb` (3 bits red, 3 bits green, 2 bits blue), so the byte is the color and there is no palette to set up. Examples: `0x00` black, `0xFF` white, `0xE0` red, `0x1C` green, `0x03` blue, `0xFC` yellow.
- The screen starts all black (zero).

### Startup state

| State | Value |
| --- | --- |
| `pc` | `0x1000` |
| `sp` (`r15`) | `memSize` |
| All other registers (including `lr`) | `0` |
| Memory | Zeroed, then the program is copied in at `0x1000` |

Because `lr` starts at 0, returning from the top level jumps into the null page and traps. Programs must end with `halt` or `sys 0` (exit).

### Program file format (v0.1)

A **flat binary**: the file is the raw bytes of the program (instructions and data, little-endian), copied into memory starting at `0x1000`. There is no header, and execution begins at `0x1000`. A structured format (header, entry point, sections) may replace this in a later version.

If the program doesn't fit between `0x1000` and `memSize`, the VM refuses to load it.

---

## 9. Assembler Pseudo-Instructions

These are expanded by the assembler. The VM never sees them, and they have no opcodes. The full assembly syntax is in [assembly.md](assembly.md).

| Pseudo | Expands to |
| --- | --- |
| `nop` | `addi r0, r0, 0` |
| `mov rd, rs` | `add rd, rs, r0` |
| `li rd, imm64` | 1 instruction (`addi rd, r0, imm`) if the value fits in a signed 16-bit immediate, else 1–4 `movz`/`movk` |
| `subi rd, rs, imm` | `addi rd, rs, -imm` |
| `not rd, rs` | `xori rd, rs, -1` |
| `neg rd, rs` | `sub rd, r0, rs` |
| `bgt rs, rt, label` | `blt rt, rs, label` |
| `ble rs, rt, label` | `bge rt, rs, label` |
| `bgtu rs, rt, label` | `bltu rt, rs, label` |
| `bleu rs, rt, label` | `bgeu rt, rs, label` |
| `beqz rs, label` | `beq rs, r0, label` |
| `bnez rs, label` | `bne rs, r0, label` |
| `ret` | `jr lr` |

Later: `push`/`pop` (two instructions each).

---

## 10. Not in v0.1

- Floating point
- Interrupts, exceptions handled by an OS, privileged mode
- Atomics, SIMD

---

## 11. Open Questions

- Structured executable format (header, entry point, sections) for a later version

---

## Changelog

- **v0.1 draft** (2026-11-09): initial design choices recorded.
- **v0.1 draft** (2026-11-09): added the opcode map and full instruction list (49 instructions; originally miscounted as 45), traps, system calls (proposed), and pseudo-instructions. Decided: mul/div/rem with a divide-by-zero trap, size-based load/store names (`ld8`…`st64`), and sign-extended immediates.
- **v0.1 draft** (2026-11-09): `r15` = `sp` decided. Register roles moved to [calling-convention.md](calling-convention.md).
- **v0.1 draft** (2026-11-09): decided branch offsets relative to the branch's own address, required data alignment, memory layout (null page, program at `0x1000`, stack at the top, 1 MiB default), `MinValue / -1` wraps, sys 4 = print string, and unknown sys traps. Noted future display system calls. Little-endian confirmed.
- **v0.1 draft** (2026-11-09): decided startup state, the null page also blocking instruction fetch, the flat binary file format, and that nonzero unused fields trap.
- **v0.1 draft** (2026-12-01): decided the screen and input design: memory-mapped devices at `0xF0000000`, a 128×128 RGB332 framebuffer with width/height registers (size chosen by the host), `sys 16` frame, `sys 17` poll char, and `sys 3` waiting for input by leaving `pc` on the `sys`.

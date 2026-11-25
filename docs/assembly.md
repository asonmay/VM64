# Stack64 Assembly Syntax

**Version:** 0.1 (draft)
**Applies to:** ISA v0.1 (see [isa.md](isa.md))

This document defines what Stack64 assembly text looks like. The assembler accepts it, and the disassembler produces it. Disassembler output is always valid assembler input, so a program can be round-tripped: assemble → disassemble → assemble gives the same bytes.

---

## 1. Overview

A source file is a list of lines. Each line holds at most one statement:

```
[label:] [instruction | directive] [// comment]
```

Every part is optional, so a line can be blank, a comment, a label on its own, or a full statement.

```
// A comment on its own line
start:                      // a label on its own line
loop:  addi r1, r1, -1      // a label, an instruction, and a comment
       bnez r1, loop
       .align 8             // a directive
```

- Whitespace (spaces and tabs) between tokens is ignored. Indentation is only for readability.
- A program is assembled in order, starting at address `0x1000`. There are no sections in v0.1. Code and data share one stream of bytes.
- Execution starts at the first byte (`0x1000`), so the first statement should be code.

---

## 2. Comments

A comment starts with `//` and runs to the end of the line.

```
addi r1, r0, 5    // r1 = 5
// whole-line comment
```

`//` inside a string or character literal is not a comment: `.ascii "a//b"` is 4 bytes.

There are no block comments.

---

## 3. Case

| Item | Case-sensitive? | Example |
| --- | --- | --- |
| Mnemonics | No | `ADDI` = `addi` = `AddI` |
| Registers | No | `R1` = `r1`, `SP` = `sp` |
| Directives | No | `.ASCIZ` = `.asciz` |
| Hex/binary prefixes and digits | No | `0X2a` = `0x2A` |
| Labels | **Yes** | `Loop` and `loop` are different labels |

---

## 4. Labels

A label names the address of the next byte emitted.

```
name:
```

- Allowed characters: letters, digits, and `_`. The first character can't be a digit.
- A label can be on its own line or followed by a statement on the same line. A label on its own line refers to the next statement.
- Several labels can point to the same address (on consecutive lines).
- A label's value is its **absolute address** (e.g. `0x1014`).
- Labels can be used before they're defined (forward references).
- Register names (`r0`–`r15`, `lr`, `sp`) can't be label names, because `jmp sp` would be ambiguous.
- Defining the same label twice is an error.

```
main:                   // main = 0x1000
    jmp end             // forward reference
end:  halt
```

Later: local labels (e.g. `.loop`) scoped to the previous global label.

---

## 5. Registers

| Name | Register |
| --- | --- |
| `r0`–`r15` | General-purpose registers |
| `lr` | Alias for `r14` |
| `sp` | Alias for `r15` |

Those are the only names. There are no other aliases (e.g. no `a0` or `t1`).

---

## 6. Numbers and Characters

| Form | Example | Value |
| --- | --- | --- |
| Decimal | `42` | 42 |
| Negative | `-5` | −5 |
| Hex | `0x2A` | 42 |
| Binary | `0b1010` | 10 |
| Character | `'A'` | 65 |
| Escaped character | `'\n'` | 10 |

- A `-` can go before any form: `-0x10` = −16.
- There are no `_` digit separators. `1_000` is an error.
- A character literal is exactly one character or one escape (see §7), and its value is that byte.
- Each place a number is used has its own allowed range (see §8 and §10). A value outside the range is an error and is never silently truncated.

---

## 7. Strings

Strings are written in double quotes and are only used by `.ascii` and `.asciz`.

```
"Hello, world!\n"
```

| Escape | Byte |
| --- | --- |
| `\n` | 10 (newline) |
| `\t` | 9 (tab) |
| `\\` | 92 (`\`) |
| `\"` | 34 (`"`) |
| `\'` | 39 (`'`) |
| `\0` | 0 |

- Any other escape (e.g. `\q`) is an error.
- A string can't span lines. An unterminated string is an error.
- Characters are ASCII. Each character is one byte.

---

## 8. Instructions and Operand Shapes

An instruction is a mnemonic followed by operands separated by commas. Each mnemonic has one **operand shape** (`OperandShape` in `Stack64.Core`), which fixes the number and kind of operands.

### Operand kinds

| Kind | Written as | Notes |
| --- | --- | --- |
| Register | `r3`, `sp`, `lr` | |
| Immediate | `5`, `-1`, `0xFF`, `'A'` | Range depends on the instruction (below) |
| Memory | `[r2+8]`, `[r2-8]`, `[r2]` | Base register + signed byte offset. `[r2]` means offset 0. |
| Target | `loop`, `0x1004` | A label or an **absolute address**. The assembler computes the offset. |

### Shapes

| Shape | Form | Example | Used by |
| --- | --- | --- | --- |
| `None` | `op` | `halt` | `halt` |
| `RdRsRt` | `op rd, rs, rt` | `add r1, r2, r3` | `add` `sub` `and` `or` `xor` `sll` `srl` `sra` `slt` `sltu` `mul` `div` `divu` `rem` `remu` |
| `RdRsImm` | `op rd, rs, imm` | `addi r1, r2, -5` | `addi` `andi` `ori` `xori` `slli` `srli` `srai` `slti` `sltiu` |
| `RdImmShift` | `op rd, imm, shift` | `movz r1, 0x1234, 16` | `movz` `movk` |
| `RdMem` | `op rd, [rs+imm]` | `ld64 r1, [sp+8]` | `ld8` … `ld64`, `st8` … `st64` |
| `RsRtLabel` | `op rs, rt, target` | `beq r1, r2, loop` | `beq` `bne` `blt` `bge` `bltu` `bgeu` |
| `Label` | `op target` | `jmp loop` | `jmp` `call` |
| `Rs` | `op rs` | `jr lr` | `jr` `callr` |
| `Imm` | `op imm` | `sys 4` | `sys` |

More examples of each shape:

```
halt

add   r1, r2, r3
sub   r4, r0, r4          // r4 = -r4
sltu  r7, r1, r2

addi  r1, r1, 1
andi  r2, r2, 0xFF
xori  r3, r3, -1          // flip every bit
slli  r4, r4, 3           // r4 *= 8
addi  r1, r0, 'A'         // character immediate

movz  r1, 0xBEEF, 0
movk  r1, 0xDEAD, 16      // r1 = 0xDEADBEEF

ld64  r1, [sp+8]
ld8u  r2, [r3]            // same as [r3+0]
ld32  r4, [r5-4]          // negative offset
st64  lr, [sp+0]          // stores lr (the first operand is the value for stores)

beq   r1, r2, done
blt   r1, r7, 0x1044      // absolute address target

jmp   loop
call  factorial

jr    lr
callr r9

sys   2
```

### Operand ranges

| Operand | Allowed values |
| --- | --- |
| `imm` in `addi` `andi` `ori` `xori` `slti` `sltiu` | −32768 to 32767 (signed 16-bit, sign-extended by the VM) |
| `imm` in `slli` `srli` `srai` | 0 to 63 |
| `imm` in `movz` / `movk` | 0 to 65535 (unsigned 16-bit) |
| `shift` in `movz` / `movk` | `0`, `16`, `32`, or `48` (written as the shift amount; encoded as 0–3) |
| Memory offset | −32768 to 32767 |
| `imm` in `sys` | 0 to 65535 (unassigned numbers assemble fine but trap in the VM) |
| Branch target | Multiple of 4, within ±32K instructions of the branch |
| Jump/call target | Multiple of 4, within ±8M instructions of the jump |

Wrong operand count, wrong operand kind (e.g. a register where a memory operand is required), or an out-of-range value is an error.

---

## 9. Pseudo-Instructions

Pseudo-instructions are written like instructions. The assembler expands them into one or more real instructions (see [isa.md §9](isa.md)).

| Pseudo | Example | Expands to |
| --- | --- | --- |
| `nop` | `nop` | `addi r0, r0, 0` |
| `mov rd, rs` | `mov r1, r10` | `add r1, r10, r0` |
| `li rd, value` | `li r1, 100000` | 1–4 instructions (below) |
| `subi rd, rs, imm` | `subi r1, r1, 1` | `addi r1, r1, -1` |
| `not rd, rs` | `not r2, r2` | `xori r2, r2, -1` |
| `neg rd, rs` | `neg r3, r3` | `sub r3, r0, r3` |
| `bgt` / `ble` / `bgtu` / `bleu` | `bgt r1, r2, big` | `blt r2, r1, big` (operands swapped) |
| `beqz rs, target` | `beqz r1, done` | `beq r1, r0, done` |
| `bnez rs, target` | `bnez r1, loop` | `bne r1, r0, loop` |
| `ret` | `ret` | `jr lr` |

### `li` sizing

`li` can take a number or a label.

- **Number:** the size is chosen from the value. 1 instruction (`addi rd, r0, imm`) if it fits in −32768…32767, otherwise 1–4 `movz`/`movk`.
- **Label:** always exactly **2 instructions**: `movz rd, low16, 0` then `movk rd, high16, 16`. The size has to be fixed because the label's address may not be known yet in the first pass (a forward reference). Label addresses must be below 4 GiB, which is always true for v0.1 memory sizes.

```
li r1, 5            // addi r1, r0, 5
li r1, -1           // addi r1, r0, -1
li r1, 0x12345      // movz r1, 0x2345, 0 ; movk r1, 0x1, 16
li r1, message      // movz r1, <low16>, 0 ; movk r1, <high16>, 16
```

`subi` takes the same range as `addi` after negation, so `subi r1, r1, -32768` is an error (32768 doesn't fit).

---

## 10. Directives

Directives start with `.` and emit data or control layout.

| Directive | Emits | Allowed values |
| --- | --- | --- |
| `.byte v, …` | 1 byte per value | −128 to 255 |
| `.half v, …` | 2 bytes per value | −32768 to 65535 |
| `.word v, …` | 4 bytes per value | −2³¹ to 2³² − 1, or a label |
| `.quad v, …` | 8 bytes per value | any 64-bit value (signed or unsigned), or a label |
| `.ascii "s"` | the string's bytes, no terminator | |
| `.asciz "s"` | the string's bytes + one `0` byte | |
| `.zero n` | `n` zero bytes | `n` ≥ 0 |
| `.align n` | zero bytes until the address is a multiple of `n` | `n` is a power of 2 |

- Multi-byte values are little-endian.
- Lists take one or more values, separated by commas. Values can be any number form from §6, including characters.
- `.half`, `.word`, and `.quad` do **not** align automatically. Use `.align` first if the data will be loaded with `ld16`/`ld32`/`ld64`, or the load traps.
- A label in `.word` or `.quad` stores that label's address. This is useful for jump tables.

Examples:

```
flags:    .byte 1, 0, 0xFF, -1, 'x'
ports:    .half 0x1234, 80
          .align 4
magic:    .word 0xCAFEBABE
          .align 8
big:      .quad -1, 0x7FFFFFFFFFFFFFFF
table:    .quad case0, case1, case2     // addresses of three labels
greeting: .ascii "hi"                   // 2 bytes: 'h' 'i'
cstring:  .asciz "hi"                   // 3 bytes: 'h' 'i' 0
buffer:   .zero 64                      // 64 zero bytes
          .align 8                      // pad to the next multiple of 8
```

### Instruction alignment

Instructions must start at a multiple of 4. If an instruction would start at an unaligned address (e.g. right after `.ascii "hi"`), the assembler reports an error telling you to add `.align 4`. It never pads automatically, so the bytes you get are exactly the bytes you wrote.

```
msg:  .ascii "hi"
      addi r1, r0, 1     // error: instruction at 0x1002 is not 4-byte aligned (add .align 4)
```

---

## 11. Errors

The assembler collects errors instead of stopping at the first one. Each error has a line, a column, and a message:

```
hello.s:12:5: error: unknown mnemonic 'adi'
```

After an error, the assembler skips to the next line and keeps going. Errors include:

- Unknown mnemonic or directive
- Wrong number or kind of operands
- Value out of range
- Undefined label, duplicate label, or a register name used as a label
- Branch/jump target out of range or not a multiple of 4
- Misaligned instruction
- Bad number literal (e.g. `0x`, `0b2`, `1_000`)
- Bad escape, unterminated string or character literal

If there are any errors, no output file is written.

---

## 12. Canonical Style (Disassembler Output)

The disassembler always prints the same style, so its output can be diffed and round-tripped.

- Mnemonics and registers in lowercase.
- One space after the mnemonic, and `", "` between operands.
- `r14` is printed as `lr`, and `r15` as `sp`. Everything else is `r0`–`r13`.
- Immediates are decimal, except `movz`/`movk` immediates, which are hex (`0x` + uppercase digits) because they're bit patterns.
- Memory operands always show the offset: `[sp+8]`, `[r2-8]`, `[r3+0]`.
- Branch and jump targets are printed as absolute hex addresses (`0x1004`), since a disassembler has no label names.
- Pseudo-instructions are **not** reconstructed. `ret` prints as `jr lr`, and `nop` as `addi r0, r0, 0`. This keeps every printed line one real instruction.
- A word that doesn't decode to a legal instruction is printed as `.word 0x6C6C6548`, so data mixed in with code still round-trips.

Example (the hello world program from §13, disassembled):

```
0x1000  movz r1, 0x1014, 0
0x1004  movk r1, 0x0, 16
0x1008  addi r2, r0, 14
0x100C  sys 4
0x1010  halt
0x1014  .word 0x6C6C6548      // "Hell": data, not code
...
```

The address column belongs to the listing format, not to the assembly. The text after it is valid assembler input.

---

## 13. Example Programs

### Hello world

```
// Prints "Hello, world!" and a newline, then stops.
main:
    li   r1, message        // r1 = address of the string
    li   r2, 14             // r2 = length in bytes
    sys  4                  // print string
    halt

message:
    .ascii "Hello, world!\n"
```

### Sum of an array (function call, loop, data)

```
// Sums five 64-bit numbers with a helper function, prints 95.
main:
    li   r1, numbers        // first argument: address of the array
    li   r2, 5              // second argument: count
    call sum
    sys  2                  // print integer (r1)
    li   r1, '\n'
    sys  1                  // print char
    halt

// sum(r1 = address, r2 = count) -> r1
// Leaf function: calls nothing, so lr doesn't need saving.
sum:
    mov  r7, r0             // total = 0
sum_loop:
    beqz r2, sum_done
    ld64 r8, [r1]
    add  r7, r7, r8
    addi r1, r1, 8
    subi r2, r2, 1
    jmp  sum_loop
sum_done:
    mov  r1, r7
    ret

    .align 8
numbers:
    .quad 10, 20, 30, 40, -5
```

---

## 14. Not in v0.1

- Expressions (`label+4`, `end - start`) and constants (`.equ`)
- Local labels (`.loop`)
- Sections (`.text`, `.data`) and an entry-point directive
- `push` / `pop` pseudo-instructions
- Including other files

---

## Changelog

- **v0.1 draft** (2026-11-25): initial syntax: `//` comments, case rules, labels, registers, numbers (no `_` separators), strings, operand shapes and ranges, pseudo-instructions, directives, alignment errors, error reporting, canonical disassembler style, and two example programs.

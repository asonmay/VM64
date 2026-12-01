// A number guessing game. It asks your name, picks a secret number from 1 to 100, and
// tells you "too high" or "too low" until you guess it.
//
// Run it with:
//   dotnet run --project src/Stack64.Cli -- run examples/guess.s
//
// Shows: reading text input, a buffer in memory, turning typed digits into a number,
// functions that follow the calling convention, and 64-bit math.
//
// The VM has no clock or random number source, so the secret comes from your name: each
// letter is mixed into a hash, and then a scrambling formula (a linear congruential
// generator) turns it into a number from 1 to 100. Different names, different secrets.

main:
    // Ask for a name, store it in the name buffer, and get its hash.
    li   r1, ask_name
    call print_str
    li   r1, name
    call read_name

    // Scramble the hash: x = hash * 6364136223846793005 + 1442695040888963407.
    // The multiply wraps around in 64 bits, which is what mixes the bits up.
    li   r7, 6364136223846793005
    mul  r1, r1, r7
    li   r7, 1442695040888963407
    add  r1, r1, r7

    // Use the high bits (they're the most random) to get a number from 1 to 100.
    srli r1, r1, 33
    li   r7, 100
    remu r1, r1, r7
    addi r10, r1, 1         // r10 = the secret (callee-saved, so calls don't change it)
    li   r11, 0             // r11 = how many guesses so far

    // Greet the player by name.
    li   r1, hello
    call print_str
    li   r1, name
    call print_str
    li   r1, intro
    call print_str

guess_loop:
    li   r1, prompt
    call print_str
    call read_number
    blt  r1, r0, quit       // -1 means the input ended
    addi r11, r11, 1

    blt  r1, r10, too_low
    bgt  r1, r10, too_high

    // Correct: print how many guesses it took.
    li   r1, win_start
    call print_str
    mov  r1, r11
    sys  2
    li   r1, win_end
    call print_str
    halt

too_low:
    li   r1, low
    call print_str
    jmp  guess_loop

too_high:
    li   r1, high
    call print_str
    jmp  guess_loop

quit:
    li   r1, bye
    call print_str
    halt

// print_str(r1 = address of a 0-terminated string)
// Prints one character at a time until it reaches the 0 byte.
print_str:
    mov  r7, r1             // r7 = pointer to the next character
ps_loop:
    ld8u r1, [r7]
    beqz r1, ps_done
    sys  1
    addi r7, r7, 1
    jmp  ps_loop
ps_done:
    ret

// read_name(r1 = buffer address) -> r1 = hash of the name
// Reads one line into the buffer (at most 31 characters, then a 0 byte) and hashes every
// character with hash = hash * 31 + character.
read_name:
    mov  r9, r1             // r9 = where the next character goes
    addi r2, r1, 31         // r2 = end of the buffer, leaving room for the 0 byte
    li   r7, 0              // r7 = hash
rn_loop:
    sys  3                  // r1 = next character, or -1 at the end of the input
    blt  r1, r0, rn_done
    li   r8, '\n'
    beq  r1, r8, rn_done

    li   r8, 31
    mul  r7, r7, r8
    add  r7, r7, r1

    bgeu r9, r2, rn_loop    // buffer full: keep hashing, but stop storing
    st8  r1, [r9]
    addi r9, r9, 1
    jmp  rn_loop
rn_done:
    st8  r0, [r9]           // end the string with a 0 byte
    mov  r1, r7
    ret

// read_number() -> r1 = the number typed on one line, or -1 if the input ended
// Digits build up the number (value = value * 10 + digit). Anything else is ignored, and
// an empty line is skipped.
read_number:
    li   r7, 0              // r7 = value so far
    li   r9, 0              // r9 = 1 once we've seen a digit
rd_loop:
    sys  3
    blt  r1, r0, rd_end
    li   r8, '\n'
    beq  r1, r8, rd_end

    li   r8, '0'
    blt  r1, r8, rd_loop
    li   r8, '9'
    bgt  r1, r8, rd_loop

    subi r1, r1, '0'        // '7' -> 7
    li   r8, 10
    mul  r7, r7, r8
    add  r7, r7, r1
    li   r9, 1
    jmp  rd_loop
rd_end:
    bnez r9, rd_have        // got a number
    blt  r1, r0, rd_eof     // input ended with nothing typed
    jmp  rd_loop            // empty line: keep reading
rd_have:
    mov  r1, r7
    ret
rd_eof:
    li   r1, -1
    ret

ask_name:   .asciz "What's your name? "
hello:      .asciz "Hi, "
intro:      .asciz "! I'm thinking of a number from 1 to 100.\n"
prompt:     .asciz "Your guess: "
low:        .asciz "Too low!\n"
high:       .asciz "Too high!\n"
win_start:  .asciz "Correct! You got it in "
win_end:    .asciz " guesses.\n"
bye:        .asciz "\nBye!\n"
name:       .zero 32

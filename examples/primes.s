// Prints every prime number below 100, one per line.
//
// Run it with:
//   dotnet run --project src/Stack64.Cli -- run examples/primes.s
//
// Shows: nested loops, rem (remainder), and leaving a loop early.
//
// For each candidate, try divisors 2, 3, 4, ... while divisor * divisor <= candidate.
// If one divides evenly, the candidate isn't prime, so stop checking right away.

main:
    li   r10, 2             // r10 = candidate

candidate_loop:
    li   r11, 2             // r11 = divisor

divisor_loop:
    // Past the square root without finding a divisor? Then it's prime.
    mul  r7, r11, r11
    bgt  r7, r10, is_prime

    // Divides evenly? Then it's not prime: skip straight to the next candidate.
    rem  r7, r10, r11
    beqz r7, next_candidate

    addi r11, r11, 1
    jmp  divisor_loop

is_prime:
    mov  r1, r10
    sys  2
    li   r1, '\n'
    sys  1

next_candidate:
    addi r10, r10, 1
    li   r7, 100
    blt  r10, r7, candidate_loop
    halt

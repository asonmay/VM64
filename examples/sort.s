// Sorts an array of ten 64-bit numbers with insertion sort, printing it before and after.
//
// Run it with:
//   dotnet run --project src/Stack64.Cli -- run examples/sort.s
//
// Shows: an array in memory, loads and stores with ld64/st64, pointer arithmetic, nested
// loops, signed comparisons (negative numbers sort first), and passing arguments in
// r1 and r2 as the calling convention says.

main:
    li   r1, before
    call print_str
    li   r1, numbers        // print_array(address, count)
    li   r2, 10
    call print_array

    li   r1, numbers        // sort(address, count)
    li   r2, 10
    call sort

    li   r1, after
    call print_str
    li   r1, numbers
    li   r2, 10
    call print_array
    halt

// sort(r1 = array address, r2 = count)
// Insertion sort: for each element, slide it left past every bigger element before it.
//   for i = 1 to count - 1:
//       key = a[i]
//       move each a[j] > key (going left from i - 1) one slot right
//       put key in the gap
// Each element is 8 bytes, so a[i] is at address + i * 8.
sort:
    li   r3, 1              // r3 = i
sort_outer:
    bge  r3, r2, sort_done
    slli r4, r3, 3          // r4 = i * 8
    add  r4, r1, r4         // r4 = address of a[i]
    ld64 r5, [r4]           // r5 = key
    addi r6, r4, -8         // r6 = address of a[j], starting at j = i - 1

sort_inner:
    bltu r6, r1, sort_insert    // went past the start of the array
    ld64 r7, [r6]
    ble  r7, r5, sort_insert    // a[j] <= key: the key goes right after it
    st64 r7, [r6+8]             // a[j + 1] = a[j]
    subi r6, r6, 8              // j = j - 1
    jmp  sort_inner

sort_insert:
    st64 r5, [r6+8]         // a[j + 1] = key
    addi r3, r3, 1
    jmp  sort_outer
sort_done:
    ret

// print_array(r1 = array address, r2 = count)
// Prints the numbers on one line, separated by spaces.
print_array:
    mov  r7, r1             // r7 = pointer to the next number
    mov  r8, r2             // r8 = numbers left
    beqz r8, pa_done
pa_loop:
    ld64 r1, [r7]
    sys  2
    addi r7, r7, 8
    subi r8, r8, 1
    beqz r8, pa_done
    li   r1, ' '
    sys  1
    jmp  pa_loop
pa_done:
    li   r1, '\n'
    sys  1
    ret

// print_str(r1 = address of a 0-terminated string)
print_str:
    mov  r7, r1
ps_loop:
    ld8u r1, [r7]
    beqz r1, ps_done
    sys  1
    addi r7, r7, 1
    jmp  ps_loop
ps_done:
    ret

before:     .asciz "Before: "
after:      .asciz "After:  "

    .align 8                // ld64/st64 need 8-byte aligned addresses
numbers:
    .quad 42, -7, 19, 0, 88, 3, -15, 64, 7, 25

// Snake: steer with W A S D, eat the red food to grow, and don't hit a wall or yourself.
//
// Run it in the web UI: pick snake and press Run. In the terminal there are no keys, so
// the snake goes straight until it hits the wall, and the score is printed.
//
// Shows: a grid of 4x4-pixel cells on the memory-mapped screen, a ring buffer that holds
// the snake's body, a byte-per-cell grid for fast collision checks, and a random number
// generator (a 64-bit LCG) for placing food. Only the cells that change are redrawn, so
// each frame is cheap.
//
// Registers that last the whole game:
//   r11 = grid width in cells, r12 = grid height in cells, r13 = address of the state
//
// The state (8 bytes each, at r13):
//   +0  head index in the ring    +8  length       +16 dir x       +24 dir y
//   +32 food x                    +40 food y       +48 score       +56 random seed
//   +64 frame count               +72 next dir x   +80 next dir y
//
// The ring buffer (body) holds 2 bytes per segment, x then y, oldest to newest. The grid
// has one byte per cell: 1 if the snake is on it, 0 if not.

main:
    li    r13, state
    li    r1, 0xF0000000
    ld32u r11, [r1+0]
    srli  r11, r11, 2           // r11 = width / 4 cells
    ld32u r12, [r1+4]
    srli  r12, r12, 2           // r12 = height / 4 cells

    li    r1, 12345             // seed the random numbers
    st64  r1, [r13+56]
    li    r1, 1                 // start moving right
    st64  r1, [r13+16]
    st64  r1, [r13+72]
    st64  r0, [r13+24]
    st64  r0, [r13+80]

    li    r10, 0                // lay out 3 segments at (4, h/2), (5, h/2), (6, h/2)
start_body:
    li    r1, 3
    bge   r10, r1, start_done
    addi  r1, r10, 4            // r1 = x
    srli  r2, r12, 1            // r2 = y
    mov   r3, r10               // r3 = ring index
    call  set_segment
    addi  r10, r10, 1
    jmp   start_body
start_done:
    li    r1, 2
    st64  r1, [r13+0]           // the head is at index 2
    li    r1, 3
    st64  r1, [r13+8]           // length 3
    call  place_food

frame:
    call  read_keys
    ld64  r1, [r13+64]          // only move every 5th frame (12 moves a second)
    addi  r1, r1, 1
    st64  r1, [r13+64]
    li    r2, 5
    remu  r1, r1, r2
    bnez  r1, frame_done
    call  step
    bnez  r1, game_over         // step returns 1 when the snake crashes
frame_done:
    sys   16
    jmp   frame

game_over:
    li    r1, game_over_text
    li    r2, 18
    sys   4
    ld64  r1, [r13+48]
    sys   2
    addi  r1, r0, '\n'
    sys   1
    halt

// read_keys()
// Takes every waiting key. W A S D pick the next direction, but never straight back
// into the snake's own neck (compared with the direction it's moving now).
read_keys:
    sys   17
    blt   r1, r0, keys_done
    ld64  r2, [r13+16]          // r2 = dir x now
    ld64  r3, [r13+24]          // r3 = dir y now
    addi  r4, r0, 'w'
    beq   r1, r4, key_up
    addi  r4, r0, 's'
    beq   r1, r4, key_down
    addi  r4, r0, 'a'
    beq   r1, r4, key_left
    addi  r4, r0, 'd'
    beq   r1, r4, key_right
    jmp   read_keys
key_up:
    bnez  r3, read_keys         // already moving up or down
    li    r5, 0
    li    r6, -1
    jmp   key_set
key_down:
    bnez  r3, read_keys
    li    r5, 0
    li    r6, 1
    jmp   key_set
key_left:
    bnez  r2, read_keys         // already moving left or right
    li    r5, -1
    li    r6, 0
    jmp   key_set
key_right:
    bnez  r2, read_keys
    li    r5, 1
    li    r6, 0
key_set:
    st64  r5, [r13+72]
    st64  r6, [r13+80]
    jmp   read_keys
keys_done:
    ret

// step() -> r1 = 1 if the snake crashed, else 0
// Moves the snake one cell. The tail leaves before the crash check, so the head can
// move into the cell the tail just left. Eating skips removing the tail, which is how
// the snake grows.
step:
    subi  sp, sp, 32
    st64  lr, [sp+0]
    st64  r10, [sp+8]           // [sp+16] = the new head's y, [sp+24] = 1 if it ate

    ld64  r1, [r13+72]          // the next direction becomes the direction
    st64  r1, [r13+16]
    ld64  r1, [r13+80]
    st64  r1, [r13+24]

    ld64  r3, [r13+0]           // r1, r2 = the head's cell
    call  get_segment
    ld64  r4, [r13+16]
    add   r10, r1, r4           // r10 = the new head's x
    ld64  r4, [r13+24]
    add   r2, r2, r4            // r2 = the new head's y
    st64  r2, [sp+16]

    blt   r10, r0, crashed      // off the grid?
    bge   r10, r11, crashed
    blt   r2, r0, crashed
    bge   r2, r12, crashed

    ld64  r1, [r13+32]          // eating the food?
    bne   r10, r1, no_food
    ld64  r1, [r13+40]
    bne   r2, r1, no_food
    ld64  r1, [r13+8]           // grow and score
    addi  r1, r1, 1
    st64  r1, [r13+8]
    ld64  r1, [r13+48]
    addi  r1, r1, 1
    st64  r1, [r13+48]
    li    r1, 1
    st64  r1, [sp+24]
    jmp   check_body
no_food:
    st64  r0, [sp+24]
    call  tail_index            // the tail leaves its cell
    mov   r3, r1
    call  get_segment
    mov   r4, r1
    mov   r5, r2
    call  grid_address
    st8   r0, [r1]
    mov   r1, r4
    mov   r2, r5
    li    r3, 0x00              // black
    call  fill_cell

check_body:
    mov   r1, r10               // running into itself?
    ld64  r2, [sp+16]
    call  grid_address
    ld8u  r2, [r1]
    bnez  r2, crashed

    ld64  r3, [r13+0]           // the head moves to the next ring slot
    addi  r3, r3, 1
    mul   r1, r11, r12          // ring size = cells in the grid
    remu  r3, r3, r1
    st64  r3, [r13+0]
    mov   r1, r10
    ld64  r2, [sp+16]
    call  set_segment

    ld64  r1, [sp+24]
    beqz  r1, step_ok
    call  place_food
step_ok:
    li    r1, 0
    jmp   step_return
crashed:
    li    r1, 1
step_return:
    ld64  lr, [sp+0]
    ld64  r10, [sp+8]
    addi  sp, sp, 32
    ret

// set_segment(r1 = x, r2 = y, r3 = ring index)
// Stores a segment in the ring, marks its grid cell, and draws it green.
set_segment:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    li    r4, body
    slli  r5, r3, 1
    add   r4, r4, r5            // r4 = body + index * 2
    st8   r1, [r4+0]
    st8   r2, [r4+1]
    mov   r6, r1
    mov   r7, r2
    call  grid_address
    li    r2, 1
    st8   r2, [r1]
    mov   r1, r6
    mov   r2, r7
    li    r3, 0x1C              // green
    call  fill_cell
    ld64  lr, [sp+0]
    addi  sp, sp, 16
    ret

// get_segment(r3 = ring index) -> r1 = x, r2 = y
get_segment:
    li    r4, body
    slli  r5, r3, 1
    add   r4, r4, r5
    ld8u  r1, [r4+0]
    ld8u  r2, [r4+1]
    ret

// tail_index() -> r1 = ring index of the oldest segment
// That's head - length + 1, wrapped around the ring.
tail_index:
    mul   r2, r11, r12          // r2 = ring size
    ld64  r1, [r13+0]
    add   r1, r1, r2            // add the ring size first so the result stays positive
    ld64  r3, [r13+8]
    sub   r1, r1, r3
    addi  r1, r1, 1
    remu  r1, r1, r2
    ret

// grid_address(r1 = x, r2 = y) -> r1 = address of that cell's grid byte
grid_address:
    mul   r2, r2, r11
    add   r1, r1, r2
    li    r2, grid
    add   r1, r1, r2
    ret

// place_food()
// Picks random cells until it finds one the snake isn't on, then draws the food there.
place_food:
    subi  sp, sp, 16
    st64  lr, [sp+0]
food_try:
    ld64  r1, [r13+56]          // seed = seed * 6364136223846793005 + 1442695040888963407
    li    r2, 6364136223846793005
    mul   r1, r1, r2
    li    r2, 1442695040888963407
    add   r1, r1, r2
    st64  r1, [r13+56]
    srli  r2, r1, 33            // the high bits are the most random
    remu  r6, r2, r11           // r6 = x
    srli  r2, r1, 45
    remu  r7, r2, r12           // r7 = y
    mov   r1, r6
    mov   r2, r7
    call  grid_address
    ld8u  r1, [r1]
    bnez  r1, food_try
    st64  r6, [r13+32]
    st64  r7, [r13+40]
    mov   r1, r6
    mov   r2, r7
    li    r3, 0xE0              // red
    call  fill_cell
    ld64  lr, [sp+0]
    addi  sp, sp, 16
    ret

// fill_cell(r1 = cell x, r2 = cell y, r3 = color)
// Fills the cell's top-left 3x3 pixels, leaving a 1-pixel gap so segments look separate.
fill_cell:
    li    r8, 0xF0000000
    ld32u r9, [r8+0]            // r9 = screen width in pixels
    slli  r2, r2, 2             // pixel y = cell y * 4
    mul   r2, r2, r9
    slli  r1, r1, 2             // pixel x = cell x * 4
    add   r1, r1, r2
    li    r8, 0xF0001000
    add   r8, r8, r1            // r8 = address of the cell's top-left pixel
    li    r1, 3                 // 3 rows
cell_row:
    st8   r3, [r8+0]
    st8   r3, [r8+1]
    st8   r3, [r8+2]
    add   r8, r8, r9
    subi  r1, r1, 1
    bnez  r1, cell_row
    ret

game_over_text:
    .ascii "Game over! Score: "

    .align 8
state:
    .zero 88
grid:
    .zero 4096                  // room for a 64x64-cell grid (a 256x256 screen)
body:
    .zero 8192                  // 2 bytes per cell of that grid

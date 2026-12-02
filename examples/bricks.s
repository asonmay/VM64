// Bricks: bounce the ball off your paddle to break all 40 bricks. You have 3 lives.
//
// Run it in the web UI: pick bricks, press Run, and hold A (left) and D (right). In the
// terminal there are no keys, so the paddle stays put and the score is printed at the end.
//
// Shows: a grid of bricks kept as one byte each in memory, collision checks by turning a
// pixel position into a row and column, and drawing only what changes each frame.
//
// Registers that last the whole game:
//   r11 = screen width, r12 = screen height, r13 = address of the state
//
// The state (8 bytes each, at r13):
//   +0  ball x       +8  ball y       +16 ball dx      +24 ball dy
//   +32 paddle x     +40 lives        +48 score        +56 bricks left
//
// Layout: 8 columns x 5 rows of bricks starting 12 pixels down, each brick one eighth of
// the screen wide and 5 pixels tall (4 drawn plus a gap). The paddle is 20x2 pixels, 6
// pixels above the bottom. The ball is 2x2 and moves 2 pixels a frame (two 1-pixel steps,
// so it can't skip through a brick).

main:
    li    r13, state
    li    r1, 0xF0000000
    ld32u r11, [r1+0]
    ld32u r12, [r1+4]

    li    r1, 3
    st64  r1, [r13+40]          // 3 lives
    li    r1, 40
    st64  r1, [r13+56]          // 40 bricks
    subi  r1, r11, 20
    srli  r1, r1, 1
    st64  r1, [r13+32]          // paddle in the middle
    call  draw_bricks
    call  serve

frame:
    call  read_keys
    call  erase_ball
    call  move_ball
    bnez  r1, after_move        // a step that ends the turn skips the second step
    call  move_ball
after_move:
    li    r2, 1
    beq   r1, r2, missed
    li    r2, 2
    beq   r1, r2, you_win
    call  draw_paddle
    call  draw_ball
    call  draw_lives
    sys   16
    jmp   frame

missed:
    ld64  r1, [r13+40]
    subi  r1, r1, 1
    st64  r1, [r13+40]
    beqz  r1, game_over
    call  serve
    call  draw_lives
    sys   16
    jmp   frame

game_over:
    call  draw_lives
    li    r1, game_over_text
    li    r2, 18
    sys   4
    jmp   print_score
you_win:
    call  draw_paddle
    li    r1, you_win_text
    li    r2, 16
    sys   4
print_score:
    ld64  r1, [r13+48]
    sys   2
    addi  r1, r0, '\n'
    sys   1
    halt

// read_keys()
// Takes every waiting key. A and D move the paddle 3 pixels, kept on the screen.
read_keys:
    sys   17
    blt   r1, r0, keys_done
    ld64  r2, [r13+32]
    addi  r3, r0, 'a'
    bne   r1, r3, not_left
    subi  r2, r2, 3
not_left:
    addi  r3, r0, 'd'
    bne   r1, r3, not_right
    addi  r2, r2, 3
not_right:
    bge   r2, r0, left_ok
    li    r2, 0
left_ok:
    subi  r3, r11, 20
    ble   r2, r3, right_ok
    mov   r2, r3
right_ok:
    st64  r2, [r13+32]
    jmp   read_keys
keys_done:
    ret

// serve()
// Puts the ball just above the middle of the paddle, heading up and to the right.
serve:
    ld64  r1, [r13+32]
    addi  r1, r1, 9
    st64  r1, [r13+0]
    subi  r1, r12, 9
    st64  r1, [r13+8]
    li    r1, 1
    st64  r1, [r13+16]
    li    r1, -1
    st64  r1, [r13+24]
    ret

// move_ball() -> r1 = 0 to keep going, 1 if the ball fell past the paddle, 2 if every
// brick is gone
// Moves the ball 1 pixel and bounces it off the walls, the bricks, and the paddle.
move_ball:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    ld64  r1, [r13+0]           // r1 = x
    ld64  r2, [r13+8]           // r2 = y
    ld64  r3, [r13+16]          // r3 = dx
    ld64  r4, [r13+24]          // r4 = dy
    add   r1, r1, r3
    add   r2, r2, r4

    bge   r1, r0, wall_left_ok  // left and right walls
    li    r1, 0
    li    r3, 1
wall_left_ok:
    subi  r5, r11, 2
    ble   r1, r5, wall_right_ok
    mov   r1, r5
    li    r3, -1
wall_right_ok:
    bge   r2, r0, ceiling_ok    // the ceiling
    li    r2, 0
    li    r4, 1
ceiling_ok:
    st64  r1, [r13+0]
    st64  r2, [r13+8]
    st64  r3, [r13+16]
    st64  r4, [r13+24]

    call  hit_brick             // bricks
    bnez  r1, check_paddle
    ld64  r1, [r13+56]          // that was the last brick?
    beqz  r1, all_bricks_gone

check_paddle:
    ld64  r1, [r13+0]
    ld64  r2, [r13+8]
    ld64  r4, [r13+24]
    blt   r4, r0, check_floor   // only when falling
    subi  r5, r12, 8            // the ball's bottom touches the paddle's top
    bne   r2, r5, check_floor
    ld64  r6, [r13+32]          // r6 = paddle x
    addi  r7, r1, 1
    blt   r7, r6, check_floor   // the ball is left of the paddle
    addi  r7, r6, 19
    bgt   r1, r7, check_floor   // the ball is right of the paddle
    li    r4, -1                // bounce up
    st64  r4, [r13+24]
    sub   r7, r1, r6            // left half sends it left, right half sends it right
    li    r3, -1
    li    r8, 9
    blt   r7, r8, aim_done
    li    r3, 1
aim_done:
    st64  r3, [r13+16]

check_floor:
    subi  r5, r12, 2
    bgt   r2, r5, fell
    li    r1, 0
    jmp   move_return
fell:
    li    r1, 1
    jmp   move_return
all_bricks_gone:
    li    r1, 2
move_return:
    ld64  lr, [sp+0]
    addi  sp, sp, 16
    ret

// hit_brick() -> r1 = 1 if the ball is still going (whether or not it hit), 0 if it just
// broke a brick (so the caller checks whether it was the last one)
// Looks at the ball's leading corner: the pixel it is moving into. If that pixel is in
// a live brick, the brick breaks and the ball bounces back vertically.
hit_brick:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    ld64  r1, [r13+0]
    ld64  r2, [r13+8]
    ld64  r3, [r13+16]
    ld64  r4, [r13+24]
    blt   r3, r0, corner_x_done // moving right: use the right column of the ball
    addi  r1, r1, 1
corner_x_done:
    blt   r4, r0, corner_y_done // moving down: use the bottom row of the ball
    addi  r2, r2, 1
corner_y_done:
    subi  r2, r2, 12            // r2 = y within the brick area
    blt   r2, r0, no_hit
    li    r5, 25                // 5 rows of 5 pixels
    bge   r2, r5, no_hit
    li    r5, 5
    divu  r2, r2, r5            // r2 = row
    srli  r5, r11, 3            // r5 = brick width
    divu  r1, r1, r5            // r1 = column
    li    r5, 8
    bge   r1, r5, no_hit
    slli  r6, r2, 3
    add   r6, r6, r1            // r6 = row * 8 + column
    li    r7, bricks
    add   r7, r7, r6
    ld8u  r8, [r7]
    beqz  r8, no_hit

    st8   r0, [r7]              // break it
    ld64  r8, [r13+48]
    addi  r8, r8, 1
    st64  r8, [r13+48]
    ld64  r8, [r13+56]
    subi  r8, r8, 1
    st64  r8, [r13+56]
    ld64  r4, [r13+24]          // bounce
    neg   r4, r4
    st64  r4, [r13+24]
    mov   r3, r2                // erase it
    mov   r2, r1
    li    r1, 0x00
    call  fill_brick
    li    r1, 0
    jmp   hit_return
no_hit:
    li    r1, 1
hit_return:
    ld64  lr, [sp+0]
    addi  sp, sp, 16
    ret

// draw_bricks()
// Marks all 40 bricks alive and draws them, one color per row.
draw_bricks:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    st64  r10, [sp+8]
    li    r10, 0                // r10 = brick number, 0 to 39
draw_next_brick:
    li    r1, 40
    bge   r10, r1, bricks_drawn
    li    r1, bricks
    add   r1, r1, r10
    li    r2, 1
    st8   r2, [r1]
    srli  r3, r10, 3            // r3 = row
    andi  r2, r10, 7            // r2 = column
    li    r1, row_colors
    add   r1, r1, r3
    ld8u  r1, [r1]              // r1 = this row's color
    call  fill_brick
    addi  r10, r10, 1
    jmp   draw_next_brick
bricks_drawn:
    ld64  lr, [sp+0]
    ld64  r10, [sp+8]
    addi  sp, sp, 16
    ret

// fill_brick(r1 = color, r2 = column, r3 = row)
// Fills one brick: (brick width - 1) x 4 pixels, leaving a gap to the right and below.
fill_brick:
    mov   r5, r1
    srli  r4, r11, 3            // r4 = brick width
    mul   r1, r2, r4            // x = column * width
    li    r6, 5
    mul   r2, r3, r6
    addi  r2, r2, 12            // y = 12 + row * 5
    subi  r3, r4, 1
    li    r4, 4
    jmp   fill_rect

// draw_paddle()
// Clears the paddle's rows, then draws the paddle where it is now.
draw_paddle:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    li    r1, 0
    subi  r2, r12, 6
    mov   r3, r11
    li    r4, 2
    li    r5, 0x00
    call  fill_rect
    ld64  r1, [r13+32]
    subi  r2, r12, 6
    li    r3, 20
    li    r4, 2
    li    r5, 0xFF              // white
    call  fill_rect
    ld64  lr, [sp+0]
    addi  sp, sp, 16
    ret

// erase_ball() and draw_ball()
// Paint the ball's 2x2 square black or yellow.
erase_ball:
    li    r5, 0x00
    jmp   ball_square
draw_ball:
    li    r5, 0xFC
ball_square:
    ld64  r1, [r13+0]
    ld64  r2, [r13+8]
    li    r3, 2
    li    r4, 2
    jmp   fill_rect

// draw_lives()
// Shows one small square per life in the top-right corner.
draw_lives:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    st64  r10, [sp+8]
    subi  r1, r11, 14           // clear the corner
    li    r2, 3
    li    r3, 14
    li    r4, 2
    li    r5, 0x00
    call  fill_rect
    li    r10, 0
draw_next_life:
    ld64  r1, [r13+40]
    bge   r10, r1, lives_drawn
    slli  r1, r10, 2
    sub   r1, r11, r1
    subi  r1, r1, 4             // x = width - 4 - 4 * i
    li    r2, 3
    li    r3, 2
    li    r4, 2
    li    r5, 0xE3              // pink
    call  fill_rect
    addi  r10, r10, 1
    jmp   draw_next_life
lives_drawn:
    ld64  lr, [sp+0]
    ld64  r10, [sp+8]
    addi  sp, sp, 16
    ret

// fill_rect(r1 = x, r2 = y, r3 = width, r4 = height, r5 = color)
// Fills a rectangle. Pixel (x, y) is at 0xF0001000 + y * screen width + x.
fill_rect:
    mul   r8, r2, r11
    add   r8, r8, r1
    li    r6, 0xF0001000
    add   r6, r6, r8            // r6 = address of the top-left pixel
fill_row:
    beqz  r4, fill_done
    li    r8, 0
fill_column:
    bge   r8, r3, fill_next_row
    add   r9, r6, r8
    st8   r5, [r9]
    addi  r8, r8, 1
    jmp   fill_column
fill_next_row:
    add   r6, r6, r11
    subi  r4, r4, 1
    jmp   fill_row
fill_done:
    ret

row_colors:
    .byte 0xE0, 0xF0, 0xFC, 0x1C, 0x1F    // red, orange, yellow, green, cyan
game_over_text:
    .ascii "Game over! Score: "
you_win_text:
    .ascii "You win! Score: "

    .align 8
state:
    .zero 64
bricks:
    .zero 40

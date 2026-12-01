// Pong: you against the computer. First to 5 points wins.
//
// Run it in the web UI: pick pong, press Run, click the screen, and hold W (up) and
// S (down) to move the left paddle. It also runs in the terminal with no screen and no
// keys, where the computer plays a paddle that never moves and the score is printed.
//
// Shows: drawing to the memory-mapped screen, a game loop with one sys 16 per frame,
// reading keys with sys 17 (poll char) without waiting, collisions, and game state kept
// in memory. The screen size is read from the screen's registers, so the game fits
// any screen at least 48x24.
//
// Registers that last the whole game (callee-saved, so calls don't change them):
//   r11 = screen width, r12 = screen height, r13 = address of the game state
//
// The game state (8 bytes each, at r13):
//   +0  ball x       +8  ball y       +16 ball dx      +24 ball dy
//   +32 left y       +40 right y      +48 left score   +56 right score
//   +64 frame count
//
// Sizes: paddles are 2x16 pixels, the ball is 2x2. The left paddle is at x = 4 and the
// right paddle at x = width - 6.

main:
    li    r13, state
    li    r1, 0xF0000000        // the screen's registers
    ld32u r11, [r1+0]           // r11 = width
    ld32u r12, [r1+4]           // r12 = height

    subi  r1, r12, 16           // both paddles start in the middle
    srli  r1, r1, 1
    st64  r1, [r13+32]
    st64  r1, [r13+40]
    li    r1, 1                 // the first serve goes right and down
    st64  r1, [r13+16]
    st64  r1, [r13+24]
    call  center_ball

frame:
    call  read_keys
    call  move_computer
    call  move_ball
    beqz  r1, draw_frame        // move_ball returns 1 if someone scored
    call  print_score
    ld64  r1, [r13+48]
    li    r2, 5
    beq   r1, r2, player_wins
    ld64  r1, [r13+56]
    beq   r1, r2, computer_wins
    call  serve
draw_frame:
    call  draw
    sys   16                    // frame done: show it and wait for the next one
    jmp   frame

player_wins:
    call  center_ball           // the ball is off the edge, so put it back before drawing
    call  draw
    li    r1, you_win
    li    r2, 9
    sys   4
    halt

computer_wins:
    call  center_ball           // the ball is off the edge, so put it back before drawing
    call  draw
    li    r1, computer_wins_text
    li    r2, 15
    sys   4
    halt

// read_keys()
// Takes every key waiting in the input (sys 17 returns -1 when there are none left), so
// keys never pile up. W moves the left paddle up 2 pixels, S moves it down 2.
read_keys:
    sys   17
    blt   r1, r0, read_keys_done
    ld64  r2, [r13+32]          // r2 = left paddle y
    addi  r3, r0, 'w'
    bne   r1, r3, not_up
    subi  r2, r2, 2
not_up:
    addi  r3, r0, 's'
    bne   r1, r3, not_down
    addi  r2, r2, 2
not_down:
    bge   r2, r0, above_top     // keep the paddle on the screen
    li    r2, 0
above_top:
    subi  r3, r12, 16
    ble   r2, r3, below_bottom
    mov   r2, r3
below_bottom:
    st64  r2, [r13+32]
    jmp   read_keys
read_keys_done:
    ret

// move_computer()
// The right paddle follows the ball, but only every other frame, so a fast ball can get
// past it.
move_computer:
    ld64  r1, [r13+64]
    addi  r1, r1, 1
    st64  r1, [r13+64]
    andi  r1, r1, 1
    bnez  r1, computer_done
    ld64  r2, [r13+40]          // r2 = right paddle y
    ld64  r3, [r13+8]           // r3 = ball y
    addi  r4, r2, 7             // r4 = the y that lines the ball up with the paddle's middle
    blt   r4, r3, computer_down
    bgt   r4, r3, computer_up
    ret
computer_down:
    subi  r5, r12, 16
    bge   r2, r5, computer_done
    addi  r2, r2, 1
    st64  r2, [r13+40]
    ret
computer_up:
    beqz  r2, computer_done
    subi  r2, r2, 1
    st64  r2, [r13+40]
computer_done:
    ret

// move_ball() -> r1 = 1 if someone scored, else 0
// Moves the ball one step, bounces it off the top, bottom, and paddles, and adds a point
// when it leaves the screen on the left or right.
move_ball:
    ld64  r1, [r13+0]           // r1 = x
    ld64  r2, [r13+8]           // r2 = y
    ld64  r3, [r13+16]          // r3 = dx
    ld64  r4, [r13+24]          // r4 = dy
    add   r1, r1, r3
    add   r2, r2, r4

    bge   r2, r0, top_ok        // bounce off the top
    li    r2, 0
    neg   r4, r4
top_ok:
    subi  r5, r12, 2            // bounce off the bottom (lowest y for a 2-tall ball)
    ble   r2, r5, bottom_ok
    mov   r2, r5
    neg   r4, r4
bottom_ok:

    bge   r3, r0, check_right   // moving left: check the left paddle
    li    r5, 6                 // the ball touches the left paddle at x = 6
    bne   r1, r5, check_scored
    ld64  r6, [r13+32]          // r6 = left paddle y
    sub   r7, r2, r6            // r7 = where the ball hit, from the paddle's top
    li    r8, -1                // -1 is the ball's bottom row touching the top edge
    blt   r7, r8, check_scored
    li    r8, 15
    bgt   r7, r8, check_scored
    li    r3, 1                 // hit: go right
    jmp   aim

check_right:
    subi  r5, r11, 8            // the ball touches the right paddle at x = width - 8
    bne   r1, r5, check_scored
    ld64  r6, [r13+40]          // r6 = right paddle y
    sub   r7, r2, r6
    li    r8, -1
    blt   r7, r8, check_scored
    li    r8, 15
    bgt   r7, r8, check_scored
    li    r3, -1                // hit: go left

aim:
    li    r4, -1                // the top of the paddle sends the ball up,
    li    r8, 5
    blt   r7, r8, check_scored
    li    r4, 0                 // the middle sends it straight,
    li    r8, 10
    blt   r7, r8, check_scored
    li    r4, 1                 // and the bottom sends it down

check_scored:
    st64  r1, [r13+0]
    st64  r2, [r13+8]
    st64  r3, [r13+16]
    st64  r4, [r13+24]
    blt   r1, r0, right_scores  // went off the left edge
    subi  r5, r11, 2
    bgt   r1, r5, left_scores   // went off the right edge
    li    r1, 0
    ret
left_scores:
    ld64  r5, [r13+48]
    addi  r5, r5, 1
    st64  r5, [r13+48]
    li    r1, 1
    ret
right_scores:
    ld64  r5, [r13+56]
    addi  r5, r5, 1
    st64  r5, [r13+56]
    li    r1, 1
    ret

// serve()
// Puts the ball back in the middle. It goes back toward whoever just got the point,
// and up or down depending on whether the total score is odd or even.
serve:
    ld64  r1, [r13+16]
    neg   r1, r1
    st64  r1, [r13+16]
    ld64  r1, [r13+48]
    ld64  r2, [r13+56]
    add   r1, r1, r2
    andi  r1, r1, 1
    li    r2, 1
    beqz  r1, serve_down
    li    r2, -1
serve_down:
    st64  r2, [r13+24]
center_ball:
    srli  r1, r11, 1            // x = width / 2 - 1
    subi  r1, r1, 1
    st64  r1, [r13+0]
    srli  r1, r12, 1            // y = height / 2 - 1
    subi  r1, r1, 1
    st64  r1, [r13+8]
    ret

// print_score()
// Prints a line like "Score: 2-1".
print_score:
    li    r1, score_text
    li    r2, 7
    sys   4
    ld64  r1, [r13+48]
    sys   2
    addi  r1, r0, '-'
    sys   1
    ld64  r1, [r13+56]
    sys   2
    addi  r1, r0, '\n'
    sys   1
    ret

// draw()
// Clears the screen and draws the net, both paddles, the ball, and the scores (one
// small square per point: green for you on the left, red for the computer on the right).
// It's not a leaf function, so it saves lr, and r10 as its loop counter, on the stack.
draw:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    st64  r10, [sp+8]
    call  clear_screen

    li    r10, 0                // the net: a dashed line down the middle
draw_net:
    addi  r1, r10, 4
    bgt   r1, r12, net_done
    srli  r1, r11, 1
    mov   r2, r10
    li    r3, 1
    li    r4, 4
    li    r5, 0x49              // dark gray
    call  fill_rect
    addi  r10, r10, 8
    jmp   draw_net
net_done:

    li    r1, 4                 // left paddle
    ld64  r2, [r13+32]
    li    r3, 2
    li    r4, 16
    li    r5, 0xFF              // white
    call  fill_rect

    subi  r1, r11, 6            // right paddle
    ld64  r2, [r13+40]
    li    r3, 2
    li    r4, 16
    li    r5, 0xFF
    call  fill_rect

    ld64  r1, [r13+0]           // ball
    ld64  r2, [r13+8]
    li    r3, 2
    li    r4, 2
    li    r5, 0xFC              // yellow
    call  fill_rect

    li    r10, 0                // your points, going left from the net
draw_left_score:
    ld64  r1, [r13+48]
    bge   r10, r1, left_score_done
    srli  r1, r11, 1
    subi  r1, r1, 6
    slli  r2, r10, 2
    sub   r1, r1, r2            // x = width / 2 - 6 - 4 * i
    li    r2, 2
    li    r3, 2
    li    r4, 2
    li    r5, 0x1C              // green
    call  fill_rect
    addi  r10, r10, 1
    jmp   draw_left_score
left_score_done:

    li    r10, 0                // the computer's points, going right from the net
draw_right_score:
    ld64  r1, [r13+56]
    bge   r10, r1, right_score_done
    srli  r1, r11, 1
    addi  r1, r1, 5
    slli  r2, r10, 2
    add   r1, r1, r2            // x = width / 2 + 5 + 4 * i
    li    r2, 2
    li    r3, 2
    li    r4, 2
    li    r5, 0xE0              // red
    call  fill_rect
    addi  r10, r10, 1
    jmp   draw_right_score
right_score_done:

    ld64  lr, [sp+0]
    ld64  r10, [sp+8]
    addi  sp, sp, 16
    ret

// clear_screen()
// Sets every pixel to black, 8 pixels at a time with st64, then 1 at a time for any
// pixels left over when the pixel count isn't a multiple of 8.
clear_screen:
    li    r6, 0xF0000000
    ld32u r7, [r6+0]
    ld32u r8, [r6+4]
    mul   r7, r7, r8            // r7 = number of pixels
    li    r6, 0xF0001000        // r6 = address of the first pixel
    add   r7, r6, r7            // r7 = address just past the last pixel
clear_eight:
    addi  r8, r6, 8
    bgtu  r8, r7, clear_one
    st64  r0, [r6]
    mov   r6, r8
    jmp   clear_eight
clear_one:
    bgeu  r6, r7, clear_done
    st8   r0, [r6]
    addi  r6, r6, 1
    jmp   clear_one
clear_done:
    ret

// fill_rect(r1 = x, r2 = y, r3 = width, r4 = height, r5 = color)
// Fills a rectangle. Pixel (x, y) is at 0xF0001000 + y * screen width + x. The caller
// keeps the rectangle on the screen.
fill_rect:
    li    r6, 0xF0000000
    ld32u r7, [r6+0]            // r7 = screen width
    mul   r8, r2, r7
    add   r8, r8, r1            // r8 = y * screen width + x
    li    r6, 0xF0001000
    add   r6, r6, r8            // r6 = address of the top-left pixel
fill_row:
    beqz  r4, fill_done
    li    r8, 0                 // r8 = column
fill_column:
    bge   r8, r3, fill_next_row
    add   r9, r6, r8
    st8   r5, [r9]
    addi  r8, r8, 1
    jmp   fill_column
fill_next_row:
    add   r6, r6, r7            // down one row
    subi  r4, r4, 1
    jmp   fill_row
fill_done:
    ret

score_text:
    .ascii "Score: "
you_win:
    .ascii "You win!\n"
computer_wins_text:
    .ascii "Computer wins!\n"

    .align 8
state:
    .zero 72

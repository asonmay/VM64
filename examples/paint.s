// Paint: draw pixel art on the screen.
//
// Run it in the web UI: pick paint and press Run.
//   W A S D   move the cursor (hold to keep moving)
//   space     hold it to draw: the pen is down while space is held
//   1 to 8    pick a color from the palette at the bottom (8 is black, an eraser)
//   c         clear the picture
//   q         quit
//
// Shows: reading and writing single pixels on the memory-mapped screen, remembering the
// pixel under the cursor so the cursor can blink without wiping the drawing, and a
// palette table in memory.
//
// Registers that last the whole program:
//   r11 = screen width, r12 = screen height, r13 = address of the state
//
// The state (8 bytes each, at r13):
//   +0  cursor x     +8  cursor y     +16 pixel under the cursor
//   +24 color number (0 to 7)         +32 pen down this frame (1) or up (0)
//   +40 frame count
//
// The picture uses every row except the bottom 8, which hold the palette.

main:
    li    r13, state
    li    r1, 0xF0000000
    ld32u r11, [r1+0]
    ld32u r12, [r1+4]

    li    r1, help_text
    li    r2, 72
    sys   4

    srli  r1, r11, 1            // cursor starts in the middle of the picture
    st64  r1, [r13+0]
    subi  r1, r12, 8
    srli  r1, r1, 1
    st64  r1, [r13+8]
    call  draw_palette

frame:
    call  read_keys
    bnez  r1, quit
    call  draw_cursor
    sys   16
    jmp   frame

quit:
    call  put_back_pixel
    li    r1, bye_text
    li    r2, 5
    sys   4
    halt

// read_keys() -> r1 = 1 if q was pressed, else 0
// Takes every key from this frame first, then acts on them. The web UI sends each held
// key once per frame, so "space this frame" means the pen is down this frame, and a
// held direction moves the cursor 1 pixel per frame. Reading everything first means the
// pen is already down before the cursor moves, whatever order the keys came in.
read_keys:
    subi  sp, sp, 32
    st64  lr, [sp+0]
    st64  r0, [sp+8]            // [sp+8] = dx this frame
    st64  r0, [sp+16]           // [sp+16] = dy this frame
    st64  r0, [r13+32]          // the pen is up unless space is held
next_key:
    sys   17
    blt   r1, r0, apply_keys
    addi  r2, r0, 'q'
    beq   r1, r2, pressed_quit
    li    r3, -1
    li    r4, 1
    addi  r2, r0, 'w'
    beq   r1, r2, key_up
    addi  r2, r0, 's'
    beq   r1, r2, key_down
    addi  r2, r0, 'a'
    beq   r1, r2, key_left
    addi  r2, r0, 'd'
    beq   r1, r2, key_right
    addi  r2, r0, ' '
    beq   r1, r2, key_pen
    addi  r2, r0, 'c'
    beq   r1, r2, key_clear
    addi  r2, r0, '1'           // '1' to '8' pick a color
    blt   r1, r2, next_key
    addi  r2, r0, '8'
    bgt   r1, r2, next_key
    subi  r1, r1, '1'
    st64  r1, [r13+24]
    call  draw_palette
    jmp   next_key
key_up:
    st64  r3, [sp+16]
    jmp   next_key
key_down:
    st64  r4, [sp+16]
    jmp   next_key
key_left:
    st64  r3, [sp+8]
    jmp   next_key
key_right:
    st64  r4, [sp+8]
    jmp   next_key
key_pen:
    st64  r4, [r13+32]
    jmp   next_key
key_clear:
    li    r1, 0
    li    r2, 0
    mov   r3, r11
    subi  r4, r12, 8
    li    r5, 0x00
    call  fill_rect
    st64  r0, [r13+16]          // the pixel under the cursor is black now
    jmp   next_key

apply_keys:
    call  pen_paints            // paint where the cursor is, if the pen is down
    ld64  r1, [sp+8]
    ld64  r2, [sp+16]
    or    r3, r1, r2
    beqz  r3, no_move
    call  move_cursor
no_move:
    li    r1, 0
    jmp   keys_return
pressed_quit:
    li    r1, 1
keys_return:
    ld64  lr, [sp+0]
    addi  sp, sp, 32
    ret

// move_cursor(r1 = dx, r2 = dy)
// Puts back the pixel the cursor was covering, moves (staying inside the picture), and
// remembers the pixel at the new spot. With the pen down, the new spot gets painted.
move_cursor:
    subi  sp, sp, 32
    st64  lr, [sp+0]
    st64  r1, [sp+8]
    st64  r2, [sp+16]
    call  put_back_pixel
    ld64  r3, [r13+0]
    ld64  r1, [sp+8]
    add   r3, r3, r1            // r3 = new x
    ld64  r4, [r13+8]
    ld64  r2, [sp+16]
    add   r4, r4, r2            // r4 = new y
    blt   r3, r0, move_done     // outside the picture: don't move
    bge   r3, r11, move_done
    blt   r4, r0, move_done
    subi  r5, r12, 8
    bge   r4, r5, move_done
    st64  r3, [r13+0]
    st64  r4, [r13+8]
move_done:
    call  pixel_address         // remember what's under the cursor now
    ld8u  r2, [r1]
    st64  r2, [r13+16]
    call  pen_paints
    ld64  lr, [sp+0]
    addi  sp, sp, 32
    ret

// pen_paints()
// With the pen down, the pixel under the cursor becomes the current color. The cursor
// is drawn on top, so this only changes what put_back_pixel will restore.
pen_paints:
    ld64  r1, [r13+32]
    beqz  r1, pen_up
    ld64  r1, [r13+24]
    li    r2, palette
    add   r2, r2, r1
    ld8u  r2, [r2]
    st64  r2, [r13+16]
pen_up:
    ret

// put_back_pixel()
// Writes the remembered pixel back where the cursor is.
put_back_pixel:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    call  pixel_address
    ld64  r2, [r13+16]
    st8   r2, [r1]
    ld64  lr, [sp+0]
    addi  sp, sp, 16
    ret

// draw_cursor()
// Blinks the cursor: white for 8 frames, then black for 8. With the pen down it shows
// the pen's color instead of black, so you can see what you're drawing with.
draw_cursor:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    ld64  r3, [r13+40]
    addi  r3, r3, 1
    st64  r3, [r13+40]
    andi  r3, r3, 8
    li    r4, 0xFF
    bnez  r3, cursor_color_done
    li    r4, 0x00
    ld64  r5, [r13+32]
    beqz  r5, cursor_color_done
    ld64  r5, [r13+24]
    li    r4, palette
    add   r4, r4, r5
    ld8u  r4, [r4]
cursor_color_done:
    call  pixel_address
    st8   r4, [r1]
    ld64  lr, [sp+0]
    addi  sp, sp, 16
    ret

// pixel_address() -> r1 = address of the pixel under the cursor
pixel_address:
    ld64  r1, [r13+0]
    ld64  r2, [r13+8]
    mul   r2, r2, r11
    add   r1, r1, r2
    li    r2, 0xF0001000
    add   r1, r1, r2
    ret

// draw_palette()
// Draws the 8 color swatches along the bottom and underlines the chosen one.
draw_palette:
    subi  sp, sp, 16
    st64  lr, [sp+0]
    st64  r10, [sp+8]
    li    r10, 0
next_swatch:
    li    r1, 8
    bge   r10, r1, swatches_done
    srli  r3, r11, 3            // r3 = swatch width
    mul   r1, r10, r3           // x = i * width
    subi  r2, r12, 7            // y = height - 7
    subi  r3, r3, 1
    li    r4, 4
    li    r5, palette
    add   r5, r5, r10
    ld8u  r5, [r5]
    beqz  r5, black_swatch      // black would be invisible, so outline it in gray
    call  fill_rect
    jmp   swatch_drawn
black_swatch:
    li    r5, 0x49
    call  fill_rect
    srli  r3, r11, 3
    mul   r1, r10, r3
    addi  r1, r1, 1
    subi  r2, r12, 6
    subi  r3, r3, 3
    li    r4, 2
    li    r5, 0x00
    call  fill_rect
swatch_drawn:
    addi  r10, r10, 1
    jmp   next_swatch
swatches_done:
    li    r1, 0                 // underline: clear the row, then mark the chosen swatch
    subi  r2, r12, 2
    mov   r3, r11
    li    r4, 1
    li    r5, 0x00
    call  fill_rect
    srli  r3, r11, 3
    ld64  r1, [r13+24]
    mul   r1, r1, r3
    subi  r2, r12, 2
    subi  r3, r3, 1
    li    r4, 1
    li    r5, 0xFF
    call  fill_rect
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
    add   r6, r6, r8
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

palette:
    .byte 0xFF, 0xE0, 0xF0, 0xFC, 0x1C, 0x1F, 0x03, 0x00
help_text:
    .ascii "Paint: WASD move, hold space to draw, 1-8 = color, c = clear, q = quit.\n"
bye_text:
    .ascii "Bye!\n"

    .align 8
state:
    .zero 48

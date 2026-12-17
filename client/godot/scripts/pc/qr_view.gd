extends Control
# Draws a QR matrix (Array of Array of bool) on a white card with a quiet zone.
var matrix: Array = []

func set_matrix(m: Array) -> void:
    matrix = m
    queue_redraw()

func _draw() -> void:
    draw_rect(Rect2(Vector2.ZERO, size), Color.WHITE)
    var n := matrix.size()
    if n == 0:
        return
    var quiet := 3
    var cell := floorf(minf(size.x, size.y) / float(n + quiet * 2))
    var off := (size - Vector2(cell, cell) * float(n)) / 2.0
    for y in n:
        for x in n:
            if matrix[y][x]:
                draw_rect(Rect2(off + Vector2(x, y) * cell, Vector2(cell, cell)), Color.BLACK)

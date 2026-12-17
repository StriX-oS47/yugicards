extends Control
## Steel-blue table, side panel and zone grid, drawn in code.

var zone_rects: Array = []   # [{rect: Rect2, kind: "monster"|"spell"|"slot"}]
var frames: Array = []       # [Rect2]
var side_panel := Rect2()

func _gradient_rect(rect: Rect2, top: Color, bottom: Color) -> void:
    var pts := PackedVector2Array([rect.position, Vector2(rect.end.x, rect.position.y), rect.end, Vector2(rect.position.x, rect.end.y)])
    draw_polygon(pts, PackedColorArray([top, top, bottom, bottom]))

func _draw() -> void:
    _gradient_rect(Rect2(Vector2.ZERO, size), Color("#9fb6d0"), Color("#667f9f"))
    var x := 0.0
    while x < size.x:
        draw_line(Vector2(x, 0), Vector2(x, size.y), Color(1, 1, 1, 0.06), 1.0)
        x += 40.0
    var y := 0.0
    while y < size.y:
        draw_line(Vector2(0, y), Vector2(size.x, y), Color(1, 1, 1, 0.06), 1.0)
        y += 40.0
    for f in frames:
        var fb := StyleBoxFlat.new()
        fb.bg_color = Color("#10264a")
        fb.border_color = Color("#d7efff")
        fb.set_border_width_all(3)
        fb.set_corner_radius_all(10)
        fb.shadow_color = Color(0, 0, 0, 0.35)
        fb.shadow_size = 6
        draw_style_box(fb, f)
    var font := ThemeDB.fallback_font
    for z in zone_rects:
        var rect: Rect2 = z["rect"]
        var kind: String = z["kind"]
        var cell := StyleBoxFlat.new()
        if kind == "monster":
            cell.bg_color = Color(0.93, 0.58, 0.5, 0.62)
            cell.border_color = Color("#ffd5cb")
        elif kind == "spell":
            cell.bg_color = Color(0.42, 0.62, 0.9, 0.55)
            cell.border_color = Color("#cfe4ff")
        else:
            cell.bg_color = Color(0.2, 0.32, 0.55, 0.35)
            cell.border_color = Color("#7aa6d8")
        cell.set_border_width_all(2)
        cell.set_corner_radius_all(6)
        draw_style_box(cell, rect)
        var inset := rect.grow(-5)
        var l := 10.0
        var col := Color(1, 1, 1, 0.45)
        for corner in [inset.position, Vector2(inset.end.x, inset.position.y), inset.end, Vector2(inset.position.x, inset.end.y)]:
            var sx := 1.0 if corner.x == inset.position.x else -1.0
            var sy := 1.0 if corner.y == inset.position.y else -1.0
            draw_line(corner, corner + Vector2(l * sx, 0), col, 2.0)
            draw_line(corner, corner + Vector2(0, l * sy), col, 2.0)
        if kind != "slot":
            var cap := "MONSTER" if kind == "monster" else "SPELL / TRAP"
            draw_string(font, rect.position + Vector2(0, rect.size.y * 0.5 + 4.0), cap, HORIZONTAL_ALIGNMENT_CENTER, rect.size.x, 10, Color(1, 1, 1, 0.38))
    if side_panel.size.x > 0.0:
        _gradient_rect(side_panel, Color("#12305a"), Color("#081530"))
        draw_line(Vector2(side_panel.end.x, 0), Vector2(side_panel.end.x, size.y), Color("#59c9f2"), 3.0)

extends Control
## One turn-phase marker (DP, SP, M1, BP, M2, EP).

var label := "DP"
var active := false:
    set(value):
        active = value
        queue_redraw()

func _draw() -> void:
    var box := StyleBoxFlat.new()
    box.bg_color = Color("#2a9fe0") if active else Color("#0d2146")
    box.border_color = Color("#d8fbff") if active else Color("#3d86b8")
    box.set_border_width_all(2)
    box.set_corner_radius_all(10)
    if active:
        box.shadow_color = Color(0.4, 0.9, 1.0, 0.7)
        box.shadow_size = 10
    draw_style_box(box, Rect2(Vector2.ZERO, size))
    var font := ThemeDB.fallback_font
    draw_string(font, Vector2(0, size.y * 0.5 + 6.0), label, HORIZONTAL_ALIGNMENT_CENTER, size.x, 17, Color.WHITE if active else Color("#79b6e0"))

extends Control
## Life point capsule with an animated counter.

var player_name := "PLAYER"
var max_lp := 8000.0
var active := false:
    set(value):
        active = value
        queue_redraw()
var lp := 8000.0:
    set(value):
        lp = value
        queue_redraw()
var target_lp := 8000

func set_player_name(value: String) -> void:
    player_name = value
    queue_redraw()

func set_lp(value: int) -> void:
    if value == target_lp:
        return
    target_lp = value
    var tween := create_tween()
    tween.tween_property(self, "lp", float(value), 0.7).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)

func _draw() -> void:
    var box := StyleBoxFlat.new()
    box.bg_color = Color("#0a1a36")
    box.border_color = Color("#8ff0ff") if active else Color("#4aa8d8")
    box.set_border_width_all(3 if active else 2)
    box.set_corner_radius_all(int(size.y * 0.5))
    if active:
        box.shadow_color = Color(0.35, 0.9, 1.0, 0.45)
        box.shadow_size = 8
    draw_style_box(box, Rect2(Vector2.ZERO, size))
    var ratio := clampf(lp / max_lp, 0.0, 1.0)
    var bar := Rect2(Vector2(size.y * 0.45, size.y - 13.0), Vector2((size.x - size.y * 0.9) * ratio, 5.0))
    var bar_col := Color("#59e0ff").lerp(Color("#ff5a5a"), clampf(1.0 - ratio * 3.0, 0.0, 1.0))
    if bar.size.x > 0.0:
        draw_rect(bar, bar_col)
    var font := ThemeDB.fallback_font
    draw_string(font, Vector2(size.y * 0.5, 17.0), player_name, HORIZONTAL_ALIGNMENT_LEFT, size.x * 0.5, 11, Color("#8fb4d6"))
    var txt := str(int(round(lp)))
    draw_string(font, Vector2(0, size.y * 0.62), txt, HORIZONTAL_ALIGNMENT_RIGHT, size.x - size.y * 0.55, 28, Color("#bff6ff"))

extends Control
## Draws one card (face-up, face-down, or an empty pile slot) entirely in code.
## All artwork here is original placeholder art.

signal hover_started(view)
signal hover_ended(view)

const CardArt = preload("res://scripts/pc/card_art.gd")

const ASPECT := 0.69
const FRAME_MONSTER := Color("#c99a45")
const FRAME_SPELL := Color("#1f9a80")
const FRAME_TRAP := Color("#b0447f")

var mode := "empty"  # empty | back | face | slot
var card: Dictionary = {}
var rotated := false
var count := -1
var slot_label := ""
var pad := 4.0
var hovered := false
var selected := false

func _init() -> void:
    mouse_filter = Control.MOUSE_FILTER_STOP
    mouse_entered.connect(_on_enter)
    mouse_exited.connect(_on_exit)

func _on_enter() -> void:
    hovered = true
    queue_redraw()
    hover_started.emit(self)

func _on_exit() -> void:
    hovered = false
    queue_redraw()
    hover_ended.emit(self)

func set_empty() -> void:
    mode = "empty"
    card = {}
    rotated = false
    count = -1
    queue_redraw()

func set_back(new_count: int = -1, is_rotated: bool = false) -> void:
    mode = "back"
    card = {}
    rotated = is_rotated
    count = new_count
    queue_redraw()

func set_face(new_card: Dictionary, is_rotated: bool = false) -> void:
    mode = "face"
    card = new_card
    rotated = is_rotated
    count = -1
    queue_redraw()

func set_slot(label: String, new_count: int = -1) -> void:
    mode = "slot"
    slot_label = label
    count = new_count
    card = {}
    rotated = false
    queue_redraw()

func art_ready(_id: String) -> void:
    queue_redraw()

func _card_id() -> String:
    return str(card.get("id", card.get("Id", "")))

func _kind_color(kind: String) -> Color:
    match kind:
        "Spell": return FRAME_SPELL
        "Trap": return FRAME_TRAP
    return FRAME_MONSTER

func _attr_color(attr: String) -> Color:
    match attr.to_upper():
        "LIGHT": return Color("#d9b85a")
        "DARK": return Color("#5b3f8f")
        "FIRE": return Color("#c5502f")
        "WATER": return Color("#2f6fc5")
        "WIND": return Color("#3d9a5a")
        "EARTH": return Color("#8a6a3a")
    return Color("#4a5d78")

func _card_rect(is_rotated: bool) -> Rect2:
    var fit_w := size.x - pad * 2.0
    var fit_h := size.y - pad * 2.0
    var cw := 0.0
    var ch := 0.0
    if is_rotated:
        cw = minf(fit_h, fit_w * ASPECT)
        ch = cw / ASPECT
    else:
        ch = minf(fit_h, fit_w / ASPECT)
        cw = ch * ASPECT
    return Rect2(Vector2(-cw / 2.0, -ch / 2.0), Vector2(cw, ch))

func _draw() -> void:
    if mode == "empty":
        return
    if mode == "slot":
        _draw_slot()
        return
    var r := _card_rect(rotated)
    draw_set_transform(size / 2.0, PI / 2.0 if rotated else 0.0, Vector2.ONE)
    draw_rect(Rect2(r.position + Vector2(3, 4), r.size), Color(0, 0, 0, 0.35))
    if mode == "back":
        _draw_back(r)
    else:
        _draw_face(r)
    if hovered or selected:
        draw_rect(r.grow(2), Color("#8ff0ff"), false, 2.5)
    draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE)
    if count >= 0:
        _draw_count()

func _draw_back(r: Rect2) -> void:
    draw_rect(r, Color("#17133a"))
    draw_rect(r, Color("#d6a84a"), false, maxf(2.0, r.size.x * 0.03))
    var inner := r.grow(-r.size.x * 0.07)
    draw_rect(inner, Color("#2b2266"))
    draw_rect(inner, Color("#a9843a"), false, 1.0)
    var c := r.get_center()
    for i in range(4):
        var k := 1.0 - float(i) * 0.2
        var rx := r.size.x * 0.34 * k
        var ry := r.size.y * 0.24 * k
        var pts := PackedVector2Array([c + Vector2(0, -ry), c + Vector2(rx, 0), c + Vector2(0, ry), c + Vector2(-rx, 0)])
        var col := Color("#d6a84a") if i % 2 == 0 else Color("#3a2f85")
        draw_colored_polygon(pts, col)
    draw_circle(c, r.size.x * 0.07, Color("#fff1c4"))

func _draw_face(r: Rect2) -> void:
    var tex: Texture2D = CardArt.texture_for(_card_id(), self)
    if tex != null:
        draw_texture_rect(tex, r, false)
        return
    var kind := str(card.get("kind", "Monster"))
    var frame := _kind_color(kind)
    var w := r.size.x
    draw_rect(r, frame)
    draw_rect(r, frame.darkened(0.45), false, maxf(1.5, w * 0.025))
    var m := w * 0.06
    var name_h := r.size.y * 0.11
    var name_rect := Rect2(r.position + Vector2(m, m), Vector2(w - m * 2.0, name_h))
    draw_rect(name_rect, Color("#f3ead2"))
    var font := ThemeDB.fallback_font
    var nm := str(card.get("name", "Unknown"))
    var fs := int(clampf(minf(w * 0.115, name_rect.size.x * 0.96 / (maxf(nm.length(), 1.0) * 0.6)), 6.0, 40.0))
    draw_string(font, name_rect.position + Vector2(w * 0.02, name_h * 0.5 + fs * 0.36), nm, HORIZONTAL_ALIGNMENT_LEFT, name_rect.size.x - w * 0.03, fs, Color("#1c1a26"))
    var art_top := name_rect.end.y + m * 1.6
    if kind == "Monster":
        var level := int(card.get("level", 0)) if card.get("level") != null else 0
        var star_r := w * 0.032
        for i in range(level):
            draw_circle(Vector2(name_rect.end.x - star_r - float(i) * star_r * 2.3, name_rect.end.y + star_r * 1.6), star_r, Color("#f0c34a"))
        art_top += star_r * 2.4
    var art_h := r.size.y * 0.44
    var art := Rect2(Vector2(r.position.x + m, art_top), Vector2(w - m * 2.0, art_h))
    var base := _attr_color(str(card.get("attribute", ""))) if kind == "Monster" else frame.darkened(0.2)
    draw_rect(art, base.darkened(0.45))
    draw_rect(Rect2(art.position, Vector2(art.size.x, art.size.y * 0.5)), base.darkened(0.2))
    draw_rect(art, Color(0, 0, 0, 0.6), false, 1.0)
    var ac := art.get_center()
    if kind == "Monster":
        draw_circle(ac + Vector2(0, -art.size.y * 0.16), art.size.y * 0.15, base.lightened(0.45))
        draw_colored_polygon(PackedVector2Array([ac + Vector2(0, -art.size.y * 0.02), ac + Vector2(art.size.x * 0.24, art.size.y * 0.42), ac + Vector2(-art.size.x * 0.24, art.size.y * 0.42)]), base.lightened(0.35))
    elif kind == "Spell":
        var pts := PackedVector2Array()
        for i in range(10):
            var ang := -PI / 2.0 + float(i) * PI / 5.0
            var rad := art.size.y * (0.36 if i % 2 == 0 else 0.15)
            pts.append(ac + Vector2(cos(ang), sin(ang)) * rad)
        draw_colored_polygon(pts, Color("#c9fff0"))
    else:
        draw_arc(ac, art.size.y * 0.3, 0.0, TAU, 28, Color("#ffd0ea"), maxf(2.0, w * 0.03))
        draw_line(ac + Vector2(-1, -1) * art.size.y * 0.2, ac + Vector2(1, 1) * art.size.y * 0.2, Color("#ffd0ea"), maxf(2.0, w * 0.03))
        draw_line(ac + Vector2(1, -1) * art.size.y * 0.2, ac + Vector2(-1, 1) * art.size.y * 0.2, Color("#ffd0ea"), maxf(2.0, w * 0.03))
    var box := Rect2(Vector2(r.position.x + m, art.end.y + m), Vector2(w - m * 2.0, r.end.y - art.end.y - m * 2.0))
    draw_rect(box, Color("#efe3c4"))
    var small := int(clampf(w * 0.105, 6.0, 30.0))
    if kind == "Monster":
        var atk := str(card.get("attack", 0))
        var def := str(card.get("defense", 0))
        draw_string(font, box.position + Vector2(w * 0.03, box.size.y * 0.5 + small * 0.36), "%s / %s" % [atk, def], HORIZONTAL_ALIGNMENT_CENTER, box.size.x - w * 0.06, small, Color("#2a1d10"))
    else:
        draw_string(font, box.position + Vector2(w * 0.03, box.size.y * 0.5 + small * 0.36), kind.to_upper() + " CARD", HORIZONTAL_ALIGNMENT_CENTER, box.size.x - w * 0.06, small, Color("#2a1d10"))

func _draw_slot() -> void:
    var r := _card_rect(false)
    r.position += size / 2.0
    var font := ThemeDB.fallback_font
    var has_cards := count > 0
    var fill := Color(0.1, 0.18, 0.35, 0.55)
    var edge := Color("#8fc4ff")
    if slot_label == "GRAVE" and has_cards:
        fill = Color("#4a4f66")
        edge = Color("#b9bfd6")
    draw_rect(r, fill)
    draw_rect(r, edge, false, 2.0)
    var c := r.get_center()
    var rad := r.size.x * 0.24
    draw_arc(c, rad, 0.0, TAU, 28, edge, 2.0)
    draw_line(c + Vector2(-rad * 0.6, 0), c + Vector2(rad * 0.6, 0), edge, 2.0)
    draw_line(c + Vector2(0, -rad * 0.6), c + Vector2(0, rad * 0.6), edge, 2.0)
    var fs := int(clampf(r.size.x * 0.13, 7.0, 16.0))
    draw_string(font, Vector2(r.position.x, r.end.y - r.size.y * 0.08), slot_label, HORIZONTAL_ALIGNMENT_CENTER, r.size.x, fs, edge)
    if count >= 0:
        _draw_count()

func _draw_count() -> void:
    var font := ThemeDB.fallback_font
    var txt := str(count)
    var fs := 12
    var w := 12.0 + txt.length() * 7.0
    var rect := Rect2(Vector2(size.x - w - 6.0, size.y - 20.0), Vector2(w, 16.0))
    draw_rect(rect, Color(0.03, 0.08, 0.18, 0.9))
    draw_rect(rect, Color("#59c9f2"), false, 1.0)
    draw_string(font, rect.position + Vector2(0, 12.5), txt, HORIZONTAL_ALIGNMENT_CENTER, w, fs, Color("#e8f8ff"))

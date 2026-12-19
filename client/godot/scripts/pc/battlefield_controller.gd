extends Control

const DuelConnectionScript = preload("res://scripts/network/duel_connection.gd")
const CardView = preload("res://scripts/pc/card_view.gd")
const LPBar = preload("res://scripts/pc/lp_bar.gd")
const PhaseChip = preload("res://scripts/pc/phase_chip.gd")
const BoardBackground = preload("res://scripts/pc/board_background.gd")
const CardArt = preload("res://scripts/pc/card_art.gd")

@export var server_http_url := "http://127.0.0.1:8080"

# Layout (1280x720 design space)
const SIDE_W := 280.0
const PHASE_X := 290.0
const PHASE_W := 46.0
const ZX := 494.0
const CELL_W := 120.0
const CELL_H := 124.0
const GAP := 8.0
const OPP_Y := 72.0
const PLR_Y := 350.0
const BOARD_CX := 810.0

const GOLD := Color("#e8bd62")
const TEXT := Color("#edf3fb")
const MUTED := Color("#8fb4d6")
const RED := Color("#ff7b7b")
const GREEN := Color("#7bd8a4")

var connection: Node
var room_code := "------"
var join_url := "Waiting for server..."
var current_state: Dictionary = {}
var zone_views: Dictionary = {}
var pile_views: Dictionary = {}
var lp_bars: Dictionary = {}
var phase_chips: Dictionary = {}
var hand_boxes: Dictionary = {}
var hand_counts: Dictionary = {"p1": -1, "p2": -1}
var background: Control
var preview: Control
var preview_name: Label
var preview_meta: Label
var preview_text: Label
var turn_label: Label
var active_label: Label
var room_chip: Button
var chip_status: Label
var lobby_panel: Control
var lobby_code: Button
var lobby_url: Label
var qr_view: Control
const QRView = preload("res://scripts/pc/qr_view.gd")
const QRCode = preload("res://scripts/pc/qr_code.gd")
var lobby_status: Label
var http_room: HTTPRequest
var http_network: HTTPRequest

func _ready() -> void:
    var art := CardArt.new()
    art.base_url = server_http_url
    add_child(art)
    _build_interface()
    http_room = HTTPRequest.new()
    add_child(http_room)
    http_room.request_completed.connect(_on_room_created)
    http_network = HTTPRequest.new()
    add_child(http_network)
    http_network.request_completed.connect(_on_network_received)
    _create_room()

func _text(value: String, size: int, color: Color, rect: Rect2, align := HORIZONTAL_ALIGNMENT_LEFT) -> Label:
    var label := Label.new()
    label.text = value
    label.add_theme_font_size_override("font_size", size)
    label.add_theme_color_override("font_color", color)
    label.horizontal_alignment = align
    label.position = rect.position
    label.size = rect.size
    label.mouse_filter = Control.MOUSE_FILTER_IGNORE
    return label

func _build_interface() -> void:
    set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    background = BoardBackground.new()
    background.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    background.mouse_filter = Control.MOUSE_FILTER_IGNORE
    add_child(background)
    background.side_panel = Rect2(0, 0, SIDE_W, 720)

    # Zone blocks: opponent on top (spell/trap row above monsters), player below (monsters above spell/trap).
    var block_w := CELL_W * 5.0 + GAP * 4.0
    background.frames.append(Rect2(ZX - 8, OPP_Y - 8, block_w + 16, CELL_H * 2.0 + GAP + 16))
    background.frames.append(Rect2(ZX - 8, PLR_Y - 8, block_w + 16, CELL_H * 2.0 + GAP + 16))
    _add_zone_row("p2_st", OPP_Y, "spell")
    _add_zone_row("p2_mon", OPP_Y + CELL_H + GAP, "monster")
    _add_zone_row("p1_mon", PLR_Y, "monster")
    _add_zone_row("p1_st", PLR_Y + CELL_H + GAP, "spell")

    # Piles: left/right columns, point-symmetric between the two players.
    var left_x := ZX - 8.0 - 12.0 - 104.0
    var right_x := ZX + block_w + 8.0 + 12.0
    _add_pile("p2_deck", "DECK", left_x, OPP_Y)
    _add_pile("p2_fusion", "FUSION", left_x, OPP_Y + CELL_H + GAP)
    _add_pile("p2_grave", "GRAVE", right_x, OPP_Y)
    _add_pile("p2_field", "FIELD", right_x, OPP_Y + CELL_H + GAP)
    _add_pile("p1_field", "FIELD", left_x, PLR_Y)
    _add_pile("p1_grave", "GRAVE", left_x, PLR_Y + CELL_H + GAP)
    _add_pile("p1_fusion", "FUSION", right_x, PLR_Y)
    _add_pile("p1_deck", "DECK", right_x, PLR_Y + CELL_H + GAP)

    # Hands (card backs only: private cards stay on each player's phone).
    for pid in ["p2", "p1"]:
        var box := Control.new()
        box.mouse_filter = Control.MOUSE_FILTER_IGNORE
        add_child(box)
        hand_boxes[pid] = box

    # Sidebar
    lp_bars["p2"] = _make_lp(Rect2(10, 10, 260, 50), "OPPONENT")
    lp_bars["p1"] = _make_lp(Rect2(10, 660, 260, 50), "PLAYER 1")
    preview = CardView.new()
    preview.position = Vector2(10, 68)
    preview.size = Vector2(260, 378)
    preview.pad = 0.0
    preview.mouse_filter = Control.MOUSE_FILTER_IGNORE
    add_child(preview)
    var text_panel := Panel.new()
    var tp := StyleBoxFlat.new()
    tp.bg_color = Color("#0a1a36")
    tp.border_color = Color("#4aa8d8")
    tp.set_border_width_all(2)
    tp.set_corner_radius_all(6)
    text_panel.add_theme_stylebox_override("panel", tp)
    text_panel.position = Vector2(10, 452)
    text_panel.size = Vector2(260, 200)
    text_panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
    add_child(text_panel)
    preview_name = _text("", 15, GOLD, Rect2(8, 6, 244, 22))
    text_panel.add_child(preview_name)
    preview_meta = _text("", 11, MUTED, Rect2(8, 28, 244, 18))
    text_panel.add_child(preview_meta)
    preview_text = _text("", 12, TEXT, Rect2(8, 50, 244, 144))
    preview_text.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    text_panel.add_child(preview_text)
    _show_preview({})

    # Phase column
    var phases := ["DP", "SP", "M1", "BP", "M2", "EP"]
    var chip_h := 52.0
    var chip_gap := 14.0
    var top := (720.0 - (chip_h * 6.0 + chip_gap * 5.0)) / 2.0
    for i in range(phases.size()):
        var chip := PhaseChip.new()
        chip.label = phases[i]
        chip.position = Vector2(PHASE_X, top + float(i) * (chip_h + chip_gap))
        chip.size = Vector2(PHASE_W, chip_h)
        chip.mouse_filter = Control.MOUSE_FILTER_IGNORE
        add_child(chip)
        phase_chips[phases[i]] = chip
    turn_label = _text("TURN 1", 11, TEXT, Rect2(PHASE_X - 6, top - 44, PHASE_W + 12, 18), HORIZONTAL_ALIGNMENT_CENTER)
    add_child(turn_label)
    active_label = _text("", 11, GOLD, Rect2(PHASE_X - 6, top + chip_h * 6.0 + chip_gap * 5.0 + 12, PHASE_W + 12, 18), HORIZONTAL_ALIGNMENT_CENTER)
    add_child(active_label)

    # Room chip (always visible, click to copy) and status line
    room_chip = Button.new()
    room_chip.text = "ROOM ------"
    room_chip.tooltip_text = "Click to copy room code"
    room_chip.position = Vector2(1120, 8)
    room_chip.size = Vector2(150, 30)
    room_chip.add_theme_font_size_override("font_size", 14)
    room_chip.add_theme_color_override("font_color", GOLD)
    room_chip.add_theme_stylebox_override("normal", _style(Color("#0a1a36"), Color("#4aa8d8"), 2, 14))
    room_chip.add_theme_stylebox_override("hover", _style(Color("#12305a"), Color("#8ff0ff"), 2, 14))
    room_chip.add_theme_stylebox_override("pressed", _style(Color("#12305a"), Color("#8ff0ff"), 2, 14))
    room_chip.pressed.connect(_copy_room_code)
    add_child(room_chip)
    chip_status = _text("CONNECTING...", 10, Color("#1a2c48"), Rect2(1100, 42, 170, 16), HORIZONTAL_ALIGNMENT_RIGHT)
    add_child(chip_status)

    _build_lobby()

func _style(fill: Color, border: Color, border_width: int, radius: int) -> StyleBoxFlat:
    var style := StyleBoxFlat.new()
    style.bg_color = fill
    style.border_color = border
    style.set_border_width_all(border_width)
    style.set_corner_radius_all(radius)
    return style

func _add_zone_row(key: String, y: float, kind: String) -> void:
    zone_views[key] = []
    for i in range(5):
        var rect := Rect2(ZX + float(i) * (CELL_W + GAP), y, CELL_W, CELL_H)
        background.zone_rects.append({"rect": rect, "kind": kind})
        var view: Control = CardView.new()
        view.position = rect.position
        view.size = rect.size
        view.hover_started.connect(_on_card_hover)
        view.hover_ended.connect(_on_card_unhover)
        add_child(view)
        zone_views[key].append(view)

func _add_pile(key: String, label: String, x: float, y: float) -> void:
    var rect := Rect2(x, y, 104, CELL_H)
    background.zone_rects.append({"rect": rect, "kind": "slot"})
    var view: Control = CardView.new()
    view.position = rect.position
    view.size = rect.size
    view.set_slot(label, -1)
    view.mouse_filter = Control.MOUSE_FILTER_IGNORE
    add_child(view)
    pile_views[key] = view

func _make_lp(rect: Rect2, caption: String) -> Control:
    var bar: Control = LPBar.new()
    bar.position = rect.position
    bar.size = rect.size
    bar.player_name = caption
    bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
    add_child(bar)
    return bar

func _build_lobby() -> void:
    lobby_panel = Panel.new()
    lobby_panel.add_theme_stylebox_override("panel", _style(Color(0.04, 0.1, 0.22, 0.96), Color("#8ff0ff"), 3, 16))
    lobby_panel.position = Vector2(BOARD_CX - 370, 190)
    lobby_panel.size = Vector2(740, 340)
    add_child(lobby_panel)
    lobby_panel.add_child(_text("ANIME DUEL", 30, GOLD, Rect2(0, 16, 740, 40), HORIZONTAL_ALIGNMENT_CENTER))
    lobby_panel.add_child(_text("ROOM CODE", 12, MUTED, Rect2(20, 66, 420, 18), HORIZONTAL_ALIGNMENT_CENTER))
    lobby_code = Button.new()
    lobby_code.text = "------"
    lobby_code.flat = true
    lobby_code.position = Vector2(20, 82)
    lobby_code.size = Vector2(420, 70)
    lobby_code.add_theme_font_size_override("font_size", 52)
    lobby_code.add_theme_color_override("font_color", Color("#bff6ff"))
    lobby_code.pressed.connect(_copy_room_code)
    lobby_panel.add_child(lobby_code)
    lobby_url = _text("Preparing room link...", 13, TEXT, Rect2(20, 158, 420, 50), HORIZONTAL_ALIGNMENT_CENTER)
    lobby_url.autowrap_mode = TextServer.AUTOWRAP_ARBITRARY
    lobby_panel.add_child(lobby_url)
    var copy_code_btn := Button.new()
    copy_code_btn.text = "Copy code"
    copy_code_btn.position = Vector2(60, 214)
    copy_code_btn.size = Vector2(160, 36)
    copy_code_btn.pressed.connect(_copy_room_code)
    lobby_panel.add_child(copy_code_btn)
    var copy_link_btn := Button.new()
    copy_link_btn.text = "Copy join link"
    copy_link_btn.position = Vector2(240, 214)
    copy_link_btn.size = Vector2(160, 36)
    copy_link_btn.pressed.connect(_copy_join_link)
    lobby_panel.add_child(copy_link_btn)
    qr_view = QRView.new()
    qr_view.position = Vector2(480, 72)
    qr_view.size = Vector2(230, 230)
    lobby_panel.add_child(qr_view)
    lobby_panel.add_child(_text("Scan with your phone to join", 12, MUTED, Rect2(470, 304, 250, 18), HORIZONTAL_ALIGNMENT_CENTER))
    lobby_status = _text("Waiting for server...", 14, GOLD, Rect2(20, 270, 440, 56), HORIZONTAL_ALIGNMENT_CENTER)
    lobby_status.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    lobby_panel.add_child(lobby_status)

func _set_status(short_text: String, long_text: String, color: Color = GOLD) -> void:
    chip_status.text = short_text
    lobby_status.text = long_text
    lobby_status.add_theme_color_override("font_color", color)

# ---------- card preview ----------

func _on_card_hover(view: Control) -> void:
    if view.mode == "face":
        _show_preview(view.card)
    elif view.mode == "back":
        _show_preview({"__facedown": true})

func _on_card_unhover(_view: Control) -> void:
    _show_preview({})

func _show_preview(card: Dictionary) -> void:
    if card.is_empty():
        preview.set_back(-1)
        preview_name.text = "Hover a card"
        preview_meta.text = ""
        preview_text.text = "Move the mouse over a face-up card to read it. Face-down cards stay hidden."
        return
    if card.has("__facedown"):
        preview.set_back(-1)
        preview_name.text = "Face-down card"
        preview_meta.text = ""
        preview_text.text = "Only its owner knows what this is."
        return
    preview.set_face(card)
    preview_name.text = str(card.get("name", "Unknown"))
    var kind := str(card.get("kind", ""))
    if kind == "Monster":
        preview_meta.text = "[%s / %s]  Lv %s   ATK %s  DEF %s" % [str(card.get("attribute", "-")), str(card.get("monsterType", "-")), str(card.get("level", "-")), str(card.get("attack", 0)), str(card.get("defense", 0))]
    else:
        preview_meta.text = "[%s CARD]" % kind.to_upper()
    preview_text.text = str(card.get("description", ""))

# ---------- hands ----------

func _set_hand(pid: String, count: int) -> void:
    if hand_counts[pid] == count:
        return
    hand_counts[pid] = count
    var box: Control = hand_boxes[pid]
    for child in box.get_children():
        child.queue_free()
    var spacing := minf(104.0, 560.0 / maxf(float(count), 1.0))
    var total := spacing * float(maxi(count - 1, 0)) + 100.0
    for i in range(count):
        var v: Control = CardView.new()
        v.size = Vector2(100, 150)
        v.pad = 0.0
        v.mouse_filter = Control.MOUSE_FILTER_IGNORE
        v.position = Vector2(BOARD_CX - total / 2.0 + float(i) * spacing, 626.0 if pid == "p1" else -92.0)
        v.set_back(-1)
        box.add_child(v)

# ---------- state ----------

func _phase_to_chip(phase: String) -> String:
    match phase:
        "Draw": return "DP"
        "Standby": return "SP"
        "Main1": return "M1"
        "BattleStart", "BattleStep", "Damage", "BattleEnd": return "BP"
        "Main2": return "M2"
        "End": return "EP"
    return ""

func _create_room() -> void:
    _set_status("CREATING ROOM...", "Creating room...")
    var error := http_room.request(server_http_url + "/api/rooms", PackedStringArray(["Content-Type: application/json"]), HTTPClient.METHOD_POST, "{}")
    if error != OK:
        _set_status("SERVER UNAVAILABLE", "Start the Anime Duel server, then relaunch this window.", RED)

func _on_room_created(result: int, response_code: int, _headers: PackedStringArray, body: PackedByteArray) -> void:
    if result != HTTPRequest.RESULT_SUCCESS or response_code != 200:
        _set_status("SERVER UNAVAILABLE", "Could not reach the server (result %d, HTTP %d).\nStart 'Start Anime Duel Server.bat' and relaunch." % [result, response_code], RED)
        return
    var data = JSON.parse_string(body.get_string_from_utf8())
    if not data is Dictionary:
        _set_status("INVALID RESPONSE", "The server sent something unexpected.", RED)
        return
    room_code = str(data.get("roomCode", "------"))
    room_chip.text = "ROOM " + room_code
    lobby_code.text = room_code
    lobby_url.text = "Finding your local network address..."
    _set_status("ROOM READY", "Room created. Waiting for two players to join.")
    connection = DuelConnectionScript.new()
    add_child(connection)
    connection.authenticated.connect(_on_authenticated)
    connection.public_state_received.connect(_on_public_state)
    connection.connection_error.connect(_on_connection_error)
    var ws_url := server_http_url.replace("https://", "wss://").replace("http://", "ws://") + "/ws"
    connection.connect_with_token(ws_url, str(data.get("displayToken", "")))
    http_network.request(server_http_url + "/api/network")

func _on_network_received(result: int, response_code: int, _headers: PackedStringArray, body: PackedByteArray) -> void:
    if result != HTTPRequest.RESULT_SUCCESS or response_code != 200:
        join_url = server_http_url + "/join.html?code=" + room_code
    else:
        var data = JSON.parse_string(body.get_string_from_utf8())
        var addresses: Array = data.get("lanAddresses", []) if data is Dictionary else []
        var chosen := str(addresses[0]) if not addresses.is_empty() else "127.0.0.1"
        join_url = "http://%s:8080/join.html?code=%s" % [chosen, room_code]
    lobby_url.text = join_url
    qr_view.set_matrix(QRCode.make(join_url))

func _on_authenticated(_welcome: Dictionary) -> void:
    _set_status("CONNECTED", "Display connected. Waiting for players to join on their phones...", GREEN)

func _on_public_state(state: Dictionary) -> void:
    current_state = state
    var players: Array = state.get("players", [])
    var by_id: Dictionary = {}
    for player in players:
        by_id[str(player.get("id", ""))] = player
    var started := bool(state.get("duelStarted", false))
    var active_id := str(state.get("activePlayerId", "p1"))
    for pid in ["p1", "p2"]:
        var p: Dictionary = by_id.get(pid, {})
        _update_player(pid, p, started and active_id == pid)
    var phase := str(state.get("phase", ""))
    var chip_key := _phase_to_chip(phase) if started else ""
    for key in phase_chips:
        phase_chips[key].active = (key == chip_key)
    turn_label.text = "TURN %d" % int(state.get("turnNumber", 1))
    active_label.text = active_id.to_upper() if started else ""
    lobby_panel.visible = not started
    if started:
        _set_status("DUEL IN PROGRESS" if phase != "Finished" else "DUEL FINISHED", "")
    else:
        _set_status("WAITING FOR PLAYERS", "Waiting for players to join on their phones...", GOLD)

func _update_player(pid: String, p: Dictionary, is_active: bool) -> void:
    var bar: Control = lp_bars[pid]
    bar.active = is_active
    if not p.is_empty():
        var nm := str(p.get("displayName", pid.to_upper())).to_upper()
        bar.set_player_name(nm if pid == "p1" else "OPP · " + nm)
        bar.set_lp(int(p.get("lifePoints", 8000)))
        _set_hand(pid, int(p.get("handCount", 0)))
        var deck_count := int(p.get("deckCount", 0))
        var grave_count := int(p.get("graveyardCount", 0))
        pile_views[pid + "_deck"].set_back(deck_count) if deck_count > 0 else pile_views[pid + "_deck"].set_slot("DECK", 0)
        pile_views[pid + "_grave"].set_slot("GRAVE", grave_count)
    _update_zones(pid + "_mon", p.get("monsterZones", []), "monster")
    _update_zones(pid + "_st", p.get("spellTrapZones", []), "spell")

func _update_zones(key: String, zones: Array, kind: String) -> void:
    var views: Array = zone_views[key]
    for i in range(views.size()):
        var view: Control = views[i]
        var data: Dictionary = zones[i] if i < zones.size() and zones[i] is Dictionary else {}
        if not bool(data.get("occupied", false)):
            view.set_empty()
            continue
        var is_defense := str(data.get("position", "")).contains("Defense") and kind == "monster"
        var card = data.get("card", null)
        if card is Dictionary:
            view.set_face(card, is_defense)
        else:
            view.set_back(-1, is_defense)

func _on_connection_error(message: String) -> void:
    _set_status("CONNECTION ISSUE", "Connection issue: " + message, RED)

func _copy_room_code() -> void:
    if room_code != "------":
        DisplayServer.clipboard_set(room_code)
        _set_status("CODE COPIED", "Room code copied: " + room_code, GREEN)

func _copy_join_link() -> void:
    if join_url.begins_with("http"):
        DisplayServer.clipboard_set(join_url)
        _set_status("LINK COPIED", "Join link copied: " + join_url, GREEN)

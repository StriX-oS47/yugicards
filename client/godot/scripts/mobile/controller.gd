extends Control

@export var server_url := "ws://127.0.0.1:8080/ws"
@export var session_token := "" # Paste the sessionToken returned by POST /api/rooms/{code}/join.
@onready var title_label: Label = $Title
const DuelConnectionScript = preload("res://scripts/network/duel_connection.gd")

var connection: Node
var private_hand: Array = []

func _ready() -> void:
    connection = DuelConnectionScript.new()
    add_child(connection)
    connection.authenticated.connect(_on_authenticated)
    connection.private_state_received.connect(_on_private_state)
    connection.action_result_received.connect(_on_action_result)
    connection.connection_error.connect(_on_connection_error)
    if session_token.is_empty():
        title_label.text = "Join a room and enter your session token in project settings."
        return
    connection.connect_with_token(server_url, session_token)

func _on_authenticated(welcome: Dictionary) -> void:
    title_label.text = "Connected as %s" % welcome.get("playerId", "player")

func _on_private_state(state: Dictionary) -> void:
    private_hand = state.get("hand", [])
    title_label.text = "Your private hand: %d cards" % private_hand.size()

func _on_action_result(result: Dictionary) -> void:
    title_label.text = "Action accepted" if result.get("accepted", false) else "Action rejected: %s" % result.get("reason", "unknown")

func _on_connection_error(message: String) -> void:
    title_label.text = "Connection: " + message

func press_end_turn() -> void:
    connection.send_action("end_turn")

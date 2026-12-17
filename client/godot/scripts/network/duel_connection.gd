extends Node
class_name DuelConnection

signal authenticated(welcome: Dictionary)
signal public_state_received(state: Dictionary)
signal private_state_received(state: Dictionary)
signal action_result_received(result: Dictionary)
signal connection_error(message: String)

var socket := WebSocketPeer.new()
var server_url := "ws://127.0.0.1:8080/ws"
var session_token := ""
var auth_sent := false
var is_authenticated := false

func connect_with_token(url: String, token: String) -> void:
    server_url = url
    session_token = token
    socket = WebSocketPeer.new()
    auth_sent = false
    is_authenticated = false
    var err := socket.connect_to_url(server_url)
    if err != OK:
        connection_error.emit("Could not start WebSocket connection: %s" % err)

func _process(_delta: float) -> void:
    socket.poll()
    var state := socket.get_ready_state()
    if state == WebSocketPeer.STATE_OPEN:
        if not auth_sent:
            if session_token.is_empty():
                connection_error.emit("Missing room session token.")
                socket.close()
                return
            socket.send_text(JSON.stringify({
                "protocol": 2,
                "type": "authenticate",
                "payload": {"token": session_token}
            }))
            auth_sent = true
        while socket.get_available_packet_count() > 0:
            var parsed = JSON.parse_string(socket.get_packet().get_string_from_utf8())
            if parsed is Dictionary:
                _handle_message(parsed)
    elif state == WebSocketPeer.STATE_CLOSED and auth_sent:
        auth_sent = false
        is_authenticated = false
        connection_error.emit("Connection closed. Reconnect using the same unexpired session token.")

func reconnect() -> void:
    if not session_token.is_empty():
        connect_with_token(server_url, session_token)

func request_state() -> void:
    _send_message("request_state", {})

func send_action(action: String, extra: Dictionary = {}) -> void:
    var payload := extra.duplicate()
    payload["action"] = action
    _send_message("action", payload)

func _send_message(message_type: String, payload: Dictionary) -> void:
    if socket.get_ready_state() != WebSocketPeer.STATE_OPEN or not is_authenticated:
        connection_error.emit("Not connected or authenticated.")
        return
    socket.send_text(JSON.stringify({"protocol": 2, "type": message_type, "payload": payload}))

func _handle_message(message: Dictionary) -> void:
    var payload: Dictionary = message.get("payload", {})
    match message.get("type", ""):
        "welcome":
            session_token = str(payload.get("nextSessionToken", session_token))
            is_authenticated = true
            authenticated.emit(payload)
        "public_state":
            public_state_received.emit(payload)
        "private_state":
            private_state_received.emit(payload)
        "action_result":
            action_result_received.emit(payload)
        "error":
            connection_error.emit(str(payload.get("code", "Server error")))

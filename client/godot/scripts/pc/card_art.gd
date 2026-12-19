extends Node
## Downloads card images from the server (/cardart/<id>.bmp|png|jpg|webp) and caches them as textures.
## The images are the player's own local files served by the game server; nothing is bundled with the game.

const EXTS := ["bmp", "png", "jpg", "webp"]
const POOL := 4

static var instance = null

var base_url := "http://127.0.0.1:8080"
var _tex: Dictionary = {}    # id -> Texture2D, or false when the server has no image for it
var _views: Dictionary = {}  # id -> views waiting for that image
var _queue: Array = []       # [id, extension index]
var _free: Array = []

func _ready() -> void:
    instance = self
    for i in range(POOL):
        var h := HTTPRequest.new()
        add_child(h)
        h.request_completed.connect(_on_done.bind(h))
        _free.append(h)

## Returns the texture if it is already loaded; otherwise starts loading and returns null.
## The view's art_ready(id) is called when the image arrives.
static func texture_for(id: String, view: Object) -> Texture2D:
    if instance == null or id == "":
        return null
    return instance._lookup(id, view)

func _lookup(id: String, view: Object) -> Texture2D:
    if _tex.has(id):
        var t = _tex[id]
        return t if t is Texture2D else null
    if not _views.has(id):
        _views[id] = []
        _queue.append([id, 0])
        _pump()
    if view != null and not _views[id].has(view):
        _views[id].append(view)
    return null

func _pump() -> void:
    while not _queue.is_empty() and not _free.is_empty():
        var job: Array = _queue.pop_front()
        var h: HTTPRequest = _free.pop_back()
        h.set_meta("job", job)
        var url := "%s/cardart/%s.%s" % [base_url, String(job[0]).uri_encode(), EXTS[job[1]]]
        if h.request(url) != OK:
            _free.append(h)
            _next_or_fail(job)

func _on_done(result: int, code: int, _headers: PackedStringArray, body: PackedByteArray, h: HTTPRequest) -> void:
    var job: Array = h.get_meta("job")
    _free.append(h)
    if result == HTTPRequest.RESULT_SUCCESS and code == 200:
        var img := _decode(body, EXTS[job[1]])
        if img != null:
            _finish(job[0], ImageTexture.create_from_image(img))
            _pump()
            return
    _next_or_fail(job)
    _pump()

func _next_or_fail(job: Array) -> void:
    if job[1] + 1 < EXTS.size():
        _queue.push_front([job[0], job[1] + 1])
    else:
        _finish(job[0], false)

func _decode(body: PackedByteArray, ext: String) -> Image:
    var img := Image.new()
    var err := ERR_FILE_UNRECOGNIZED
    match ext:
        "bmp": err = img.load_bmp_from_buffer(body)
        "png": err = img.load_png_from_buffer(body)
        "jpg": err = img.load_jpg_from_buffer(body)
        "webp": err = img.load_webp_from_buffer(body)
    return img if err == OK else null

func _finish(id: String, value) -> void:
    _tex[id] = value
    for v in _views.get(id, []):
        if is_instance_valid(v):
            v.art_ready(id)
    _views.erase(id)

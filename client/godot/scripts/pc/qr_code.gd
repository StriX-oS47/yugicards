extends RefCounted
# Minimal QR Code generator (byte mode, error correction L, versions 1-6, mask 0).
# Enough for a join link of up to 134 characters. make() returns an Array of rows (Array of bool), or [] if too long.

const DATA_CW := [0, 19, 34, 55, 80, 108, 136]
const ECC_PER_BLOCK := [0, 7, 10, 15, 20, 26, 18]
const BLOCKS := [0, 1, 1, 1, 1, 1, 2]
const ALIGN := [[], [], [6, 18], [6, 22], [6, 26], [6, 30], [6, 34]]

static func _mul(x: int, y: int) -> int:
    var z := 0
    for i in range(7, -1, -1):
        z = (z << 1) ^ ((z >> 7) * 0x11D)
        z ^= ((y >> i) & 1) * x
    return z

static func _rs_ecc(data: Array, degree: int) -> Array:
    var div: Array = []
    for i in degree:
        div.append(0)
    div[degree - 1] = 1
    var root := 1
    for i in degree:
        for j in degree:
            div[j] = _mul(div[j], root)
            if j + 1 < degree:
                div[j] ^= div[j + 1]
        root = _mul(root, 2)
    var res: Array = []
    for i in degree:
        res.append(0)
    for b in data:
        var factor: int = b ^ res[0]
        res.remove_at(0)
        res.append(0)
        for i in degree:
            res[i] ^= _mul(div[i], factor)
    return res

static func make(text: String) -> Array:
    var bytes := text.to_utf8_buffer()
    var ver := 0
    for v in range(1, 7):
        if bytes.size() <= DATA_CW[v] - 2:
            ver = v
            break
    if ver == 0:
        return []
    var cap: int = DATA_CW[ver]
    # bit stream
    var bits: Array = []
    for i in range(3, -1, -1):
        bits.append((0x4 >> i) & 1)
    for i in range(7, -1, -1):
        bits.append((bytes.size() >> i) & 1)
    for b in bytes:
        for i in range(7, -1, -1):
            bits.append((b >> i) & 1)
    var term: int = mini(4, cap * 8 - bits.size())
    for i in term:
        bits.append(0)
    while bits.size() % 8 != 0:
        bits.append(0)
    var data: Array = []
    for i in range(0, bits.size(), 8):
        var v := 0
        for k in 8:
            v = (v << 1) | int(bits[i + k])
        data.append(v)
    var pad := 0xEC
    while data.size() < cap:
        data.append(pad)
        pad = 0x11 if pad == 0xEC else 0xEC
    # blocks
    var nb: int = BLOCKS[ver]
    var ecc_len: int = ECC_PER_BLOCK[ver]
    var per: int = cap / nb
    var data_blocks: Array = []
    var ecc_blocks: Array = []
    for b in nb:
        var blk: Array = data.slice(b * per, (b + 1) * per)
        data_blocks.append(blk)
        ecc_blocks.append(_rs_ecc(blk, ecc_len))
    var all: Array = []
    for i in per:
        for b in nb:
            all.append(data_blocks[b][i])
    for i in ecc_len:
        for b in nb:
            all.append(ecc_blocks[b][i])
    # matrix
    var size := ver * 4 + 17
    var m: Array = []
    var fn: Array = []
    for y in size:
        var r1: Array = []
        var r2: Array = []
        for x in size:
            r1.append(false)
            r2.append(false)
        m.append(r1)
        fn.append(r2)
    # timing
    for i in size:
        m[6][i] = (i % 2 == 0)
        fn[6][i] = true
        m[i][6] = (i % 2 == 0)
        fn[i][6] = true
    # finders
    for c in [Vector2i(3, 3), Vector2i(size - 4, 3), Vector2i(3, size - 4)]:
        for dy in range(-4, 5):
            for dx in range(-4, 5):
                var xx: int = c.x + dx
                var yy: int = c.y + dy
                if xx >= 0 and xx < size and yy >= 0 and yy < size:
                    var d: int = maxi(absi(dx), absi(dy))
                    m[yy][xx] = (d != 2 and d != 4)
                    fn[yy][xx] = true
    # alignment
    var pos: Array = ALIGN[ver]
    for i in pos.size():
        for j in pos.size():
            if (i == 0 and j == 0) or (i == 0 and j == pos.size() - 1) or (i == pos.size() - 1 and j == 0):
                continue
            for dy in range(-2, 3):
                for dx in range(-2, 3):
                    m[pos[i] + dy][pos[j] + dx] = (maxi(absi(dx), absi(dy)) != 1)
                    fn[pos[i] + dy][pos[j] + dx] = true
    # format bits (ECC L = 01, mask 0)
    var fdata := (1 << 3) | 0
    var rem := fdata
    for i in 10:
        rem = (rem << 1) ^ ((rem >> 9) * 0x537)
    var fbits := ((fdata << 10) | rem) ^ 0x5412
    var set_fn := func(x: int, y: int, dark: bool) -> void:
        m[y][x] = dark
        fn[y][x] = true
    for i in 6:
        set_fn.call(8, i, ((fbits >> i) & 1) != 0)
    set_fn.call(8, 7, ((fbits >> 6) & 1) != 0)
    set_fn.call(8, 8, ((fbits >> 7) & 1) != 0)
    set_fn.call(7, 8, ((fbits >> 8) & 1) != 0)
    for i in range(9, 15):
        set_fn.call(14 - i, 8, ((fbits >> i) & 1) != 0)
    for i in 8:
        set_fn.call(size - 1 - i, 8, ((fbits >> i) & 1) != 0)
    for i in range(8, 15):
        set_fn.call(8, size - 15 + i, ((fbits >> i) & 1) != 0)
    set_fn.call(8, size - 8, true)
    # codewords
    var idx := 0
    var total_bits := all.size() * 8
    var right := size - 1
    while right >= 1:
        if right == 6:
            right = 5
        for vert in size:
            for j in 2:
                var x := right - j
                var upward := ((right + 1) & 2) == 0
                var y := (size - 1 - vert) if upward else vert
                if not fn[y][x] and idx < total_bits:
                    m[y][x] = (((int(all[idx >> 3]) >> (7 - (idx & 7))) & 1) != 0)
                    idx += 1
        right -= 2
    # mask 0
    for y in size:
        for x in size:
            if not fn[y][x] and (x + y) % 2 == 0:
                m[y][x] = not m[y][x]
    return m

from pathlib import Path
root = Path(__file__).resolve().parents[1]
program = (root / 'server/AnimeDuel.Server/Program.cs').read_text(encoding='utf-8')
host = (root / 'server/AnimeDuel.Server/wwwroot/index.html').read_text(encoding='utf-8')
join = (root / 'server/AnimeDuel.Server/wwwroot/join.html').read_text(encoding='utf-8') + (root / 'server/AnimeDuel.Server/wwwroot/controller.js').read_text(encoding='utf-8')
room_service = (root / 'server/AnimeDuel.Server/Services/RoomService.cs').read_text(encoding='utf-8')
engine = (root / 'server/AnimeDuel.Server/Services/MatchEngine.cs').read_text(encoding='utf-8')
checks = {
    'ASP.NET static files enabled': 'app.UseStaticFiles();' in program and 'app.UseDefaultFiles();' in program,
    'LAN address helper exists': 'app.MapGet("/api/network"' in program,
    'host creates room via API': "fetch('/api/rooms'" in host,
    'host authenticates display role': "type:'authenticate'" in host and 'connectDisplay(room.displayToken)' in host,
    'host link includes room code': "'/join.html?code='" in host,
    'host page has no battlefield (Godot-only)': 'LIVE DUEL FIELD' not in host and 'renderBoard' not in host,
    'join page posts display name and deck choice': "'/api/rooms/'+encodeURIComponent(code)+'/join'" in join and "deckId:deckValue()" in join,
    'server exposes starter deck recipes': 'app.MapGet("/api/decks"' in program,
    'join request DTO accepts optional DeckId': 'JoinRoomRequest(string? DisplayName = null, string? DeckId = null)' in room_service,
    'join page authenticates player': "type:'authenticate'" in join,
    'player page handles private_state without exposing it in public host UI': "m.type==='private_state'" in join and 'renderPrivate(m.payload)' in join,
    "player page stores rotated reconnect token": "sessionStorage.setItem(\'animeDuelPlayerToken\',m.payload.nextSessionToken)" in join,
    "player page attempts token-based reconnect": "connect(sessionStorage.getItem(\'animeDuelPlayerToken\'))" in join,
    'player page sends version-checked end-turn action': "action:'end_turn',expectedStateVersion:stateVersion" in join,
    'player page supports selecting private hand cards': "{kind:'hand',id:c.instanceId}" in join,
    'player page exposes summon, set monster and set spell/trap actions': all(x in join for x in ["'summon'","'set_monster'","'set_spell_trap'"]),
    'server validates and applies summon/set actions': all(x in (root / 'server/AnimeDuel.Server/Services/MatchEngine.cs').read_text(encoding='utf-8') for x in ['case \"summon\"','case \"set_monster\"','case \"set_spell_trap\"','normal_summon_already_used','zone_occupied']),
}
for label, ok in checks.items():
    print(('PASS' if ok else 'FAIL') + ': ' + label)
if not all(checks.values()):
    raise SystemExit(1)

checks = [
    ("player page exposes field monster actions", "flip_summon" in join and "change_position" in join),
    ("player page exposes battle phase and attack controls", "enter_battle_phase" in join and "targetZoneIndex" in join and "'attack'" in join),
    ("player page exposes spell activation", "activate_spell" in join),
    ("server resolves attacks and spell effects", "ResolveAttack" in engine and "ActivateSpell" in engine),
    ("server provides private own-field action identifiers", "fieldMonsters" in engine and "fieldSpellTraps" in engine),
]
for label, passed in checks:
    print(("PASS: " if passed else "FAIL: ") + label)
    if not passed:
        raise SystemExit(1)

# v0.17 visual theme and presentation contracts
for theme in ["pharaoh", "cyber_dragon", "red_eyes", "toon_world", "stardust"]:
    assert f"{theme}_arena.webp" in (root / "server/AnimeDuel.Server/wwwroot/controller.css").read_text(encoding="utf-8")
    assert (root / f"server/AnimeDuel.Server/wwwroot/theme-art/{theme}_arena.webp").exists()
    assert (root / f"server/AnimeDuel.Server/wwwroot/theme-art/{theme}_back.webp").exists()
assert 'id="themePicker"' in (root / "server/AnimeDuel.Server/wwwroot/join.html").read_text(encoding="utf-8")
assert 'MONSTER SUMMONED' in (root / "server/AnimeDuel.Server/wwwroot/controller.js").read_text(encoding="utf-8")
print("PASS: five themed browser arenas/card backs and event banners")

# Action Sounds

Any action can play a sound with the `PlaySound` effect. Use one of the built-in names, or the full path of any sound in the game or in an installed mod.

ChaosCast has no sound folder and no config section for your own sound names. To use your own `.ogg` file, put it in a content mod that the server and every player have installed, then use its path.

---

## Built-In Sound Names

| Name | Game sound | Range (blocks) | Volume |
|------|------------|----------------|--------|
| `void` | `game:sounds/effect/deepbell` | 32 | 0.5 |
| `astral` | `game:sounds/effect/receptionbell` | 32 | 1.0 |
| `fire` | `game:sounds/torch-ignite` | 16 | 1.2 |
| `steam` | `game:sounds/effect/extinguish` | 16 | 1.0 |
| `toolbreak` | `game:sounds/effect/toolbreak` | 16 | 1.0 |
| `anvil` | `game:sounds/effect/anvilhit3` | 16 | 1.0 |
| `teleport` | `game:sounds/effect/translocate-breakdimension` | 32 | 1.0 |
| `heal` | `game:sounds/player/poultice` | 16 | 1.0 |
| `hurt` | `game:sounds/player/hurt1` | 16 | 1.0 |
| `crash` | `game:sounds/effect/rockslide` | 32 | 1.0 |
| `deepbell` | `game:sounds/effect/deepbell` | 32 | 0.8 |
| `wolf` | `game:sounds/creature/wolf/growl*` (random growl) | 24 | 1.0 |
| `locust` | `game:sounds/creature/locust/idle` | 16 | 1.0 |

---

## Using Sounds in Actions

Add a `PlaySound` effect to an action in `ModConfig/ChaosCast/ActionDefinitions.json`, then run `/cast reload`.

```json
{
  "Type": "PlaySound",
  "Parameters": {
    "sound": "void",
    "volume": 1.0,
    "range": 48
  }
}
```

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `sound` | string | *(required)* | A built-in name, or a full path such as `game:sounds/effect/anvilhit3`. |
| `atPlayer` | bool | `true` | Leave this on. Both values play the sound at the target player. |
| `volume` | number | from the table | Loudness. `1.0` is normal. |
| `range` | number | from the table | How far away the sound can be heard, in blocks. |

Full paths use range 16 and volume 1.0 unless you set them.

### Finding Game Sound Paths

Game sounds are `.ogg` files in the `assets/survival/sounds` and `assets/game/sounds` folders of your Vintage Story install. Write the path from `sounds` onward, put `game:` in front, and leave off `.ogg`. For example, `assets/survival/sounds/effect/anvilhit3.ogg` becomes `game:sounds/effect/anvilhit3`.

---

## Troubleshooting

- **The server log says `Sound '...' not found`.** The name is not in the table above. Check the spelling, or use a full path.
- **No sound and no warning.** The mod cannot check whether a full path exists. Check that the file is there and that `.ogg` is not in the path.
- **Too quiet, or not heard from far away.** Raise `volume` or `range` on the effect.

---

## Related Documentation

- [Configuration Guide](DOCS-CONFIGURATION.md)
- [Effect Types Reference](DOCS-EFFECT-TYPES-REFERENCE.md)

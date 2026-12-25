# Nugget Creek: Idle Gold Rush

A calm portrait idle game about panning for gold, by Yilk Games. Swipe the water to collect gold dust and Nuggets, sell the
haul, hire a crew that keeps working while you are away, and move on to the next creek.

<p align="center">
  <img src="docs/readme/creek.jpg" alt="A small raft on the creek with gold glinting in the water" width="200"/>
  <img src="docs/readme/dredge.jpg" alt="The dredge at tier 10" width="200"/>
  <img src="docs/readme/crew.jpg" alt="Two crew candidates to choose from" width="200"/>
  <img src="docs/readme/map.jpg" alt="The map with the next creeks upstream" width="200"/>
</p>

*Pictures from development builds.*

## In the game

- One-handed play: swipe across the creek and collect everything you touch.
- 20 creeks, and a rebirth with permanent bonuses.
- 16 crew members, each with their own skill.
- Earnings while you are away.
- Daily jobs, with every reward and its odds shown up front.

**Status:** in closed testing on Google Play, not publicly available yet. Android first; the game is in English.

## How it is built

- Unity 6000.3.25f1, URP with the 2D Renderer.
- `Assets/Scripts/Core` holds the whole economy and all rules as plain C# without engine references; `Assets/Scripts/Game` is
  the Unity layer on top.
- A balance bot plays weeks of game time in seconds.

```sh
dotnet test tests/NuggetCreek.Core.Tests          # rules
dotnet run --project tests/NuggetCreek.Balance    # balance bot
```

[`docs/TESTING.md`](docs/TESTING.md) describes every test layer and [`docs/CLOUD_SAVE.md`](docs/CLOUD_SAVE.md) the cloud save.

## License

See [LICENSE](LICENSE).

## Türkçe

Dere kenarında altın aranan sakin bir idle oyun: suyu kaydır, altını topla, ekip kur, bir sonraki dereye geç. Google Play'de
kapalı testte; henüz herkese açık değil.

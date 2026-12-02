# Necro-Fantasia

A standalone Slay the Spire 2 mod focused on Doom, self-inflicted Doom, and Osty. Changes to existing cards replace their effects rather than adding duplicate cards.

The same Workshop package supports both the Steam default branch (`public`) and the public beta branch (`public-beta`). It automatically selects the implementation for game version `0.111.x`, `0.113.x`, or `0.114.x`.

Soul Storm is reworked as a 1-Energy Rare Attack dealing 6 damage. For each Soul in the Exhaust Pile when played, generate a new Soul in the discard pile (random positions in the draw pile when upgraded). Existing exhausted Souls are not moved or cloned.

Devour Life is reworked as a 1-Energy Rare Power: before drawing each turn, ALL enemies lose 1 HP and one Soul per living enemy is added to the discard pile (random positions in the draw pile when upgraded). Enemy count is captured before HP loss. Multiple copies stack; normal and upgraded copies retain their respective destinations. Playing Souls no longer triggers Summon through this Power.

## Content

- Reworks Shroud and Negative Pulse.
- Increases Doom applied by vanilla cards and their ongoing effects to 150% of the original amount. The applier receives one third of the unupgraded base amount as Doom. Stacked Countdown and Oblivion use the sum of their unupgraded base amounts, and Reaper Form still uses actual damage dealt. Round down.
- Neurosurge, Death, and Underworld, including their ongoing powers, keep their vanilla Doom behavior: no amplification and no additional self-inflicted Doom.
- Area cards apply this additional self-inflicted Doom once per play, not once per enemy. This additional Doom is not amplified again.
- Adds thirteen cards: Death and Life's Pact, Negative Energy Absorption, Together Unto Death, Endless Hatred, Blood Oath, Dark Ritual, Poisoned Draught, Borrowed Body, Soul Phantom, Shared Vengeance, Partner, Void Passage, and Negative Energy Infusion. Soul Phantom replaces Haunt in the normal card pool.
- Together Unto Death costs 0 Energy, has Retain, and does not Exhaust. When upgraded, it also prevents death from Doom for the rest of the turn, without preventing damage or death from other sources.
- Includes Chinese and English localization.

Supports game versions 0.111.x, 0.113.x and 0.114.x, and requires STS2 RitsuLib 0.6.16 or later. The 0.111 implementation is compiled against the public API snapshot and still requires playtesting with a matching game installation. It does not require Black Souls Ancients. Some new artwork uses AI-generated assets; review drafts are not included in the release files.

## Build

Void Passage is a 0-Energy Rare Skill with Ethereal and Exhaust; upgrading removes Exhaust. Give the current hand Ethereal, then Summon 2 separately for each newly affected card. Already-Ethereal cards do not count, and cards drawn by Summon reactions are not affected by this play. Only combat copies change. Its custom portrait shows void energy flowing into Osty's skeletal hand. The original Call of the Void is unchanged.

Partner is a 1-Energy Uncommon Skill requiring a living Osty: Osty absorbs the full first hit of the next attack against you, including any damage exceeding his HP. Native damage and death reactions are preserved. Summon from all sources is blocked immediately for 2 (1) turns, counting down at the end of each of your turns, including the turn it is played. Additional plays add protection charges and restricted turns. It uses custom card art, a skeletal-hand shield icon, and a crossed-out hand icon.

Negative Energy Infusion is a 1-Energy Common Attack: Osty deals 6 (8) damage to the same enemy once, plus one additional hit for each living creature with Doom. Count yourself, allies, enemies, and pets once each, regardless of Doom stacks. It does not consume Doom. The hit count is fixed before the attack and previewed on the card. No damage is dealt without a living Osty. Its custom portrait shows Osty's short, broken-wrist skeletal hand slamming diagonally, based on his appearance in Flatten.

Shared Vengeance is a 2-Energy Common Attack: deal 6 (8) damage, then Osty deals 9 (12) damage to the same target, using each attacker's own damage modifiers. Your attack still works without Osty. The second attack is skipped if the first kills the target or ends combat. Whenever your Osty dies, copies in your combat piles cost 1 less Energy for this combat, to a minimum of 0. Other players' Osty deaths and prevented deaths do not count. Its custom portrait shows the Necrobinder wielding her scythe alongside Osty's attack.

Soul Phantom replaces Haunt in the normal card pool. It is a 1-Energy Uncommon Power: after a Soul finishes drawing cards, gain 3 Block. The upgraded version also upgrades your current and future Souls for this combat, without automatically giving them Ethereal. Each additional copy played adds 3 Block per Soul; playing a normal copy never removes the upgraded effect. Only combat copies change. It reuses Haunt's portrait and power icon. Haunt remains registered for existing saves, but no longer appears in normal rewards, shops, or transformations.

- `dotnet build`: builds the DLL and synchronizes it, the manifest, both READMEs, and any existing local PCK to the game's `mods/sts2diy` directory and this project's `upload/content`. It does not rebuild the PCK.
- `dotnet build -t:ExportPck`: builds the DLL, exports a new PCK with headless Godot, and synchronizes both destinations. Use this after changing localization or artwork.
- The root loader automatically selects a separate implementation for game 0.111, 0.113 or 0.114. All three share the same PCK, assets, and localization.
- Test builds and Godot's internal publish do not deploy intermediate assemblies. Player configuration, `docs`, and review art are excluded from the upload. Building never publishes to Steam Workshop.
- PCK export has a 60-second timeout. A failed export does not proceed to copy its output. NuGet must be able to restore the runtime packs required by Godot's internal .NET publish.

Shroud is a 1-Energy Uncommon Power: every 4 Doom applications grant 1 Energy, or 2 when upgraded. Its cost and trigger interval do not change on upgrade. Additional plays stack the Energy reward and share the same progress counter.

Negative Pulse grants 7 (9) Block and applies 16 (22) Doom to all enemies and 3 Doom to yourself, upgraded or not. It does not apply Doom to allies or Osty. The self-inflicted Doom occurs once per play, regardless of enemy count.

Endless Hatred: Osty deaths grant 50% (75%) multiplicative damage from the next turn. Deaths on consecutive turns build the multiplier; multiple deaths in one turn count separately. Normal copies progress through 1.5x, 2.25x, and 3.375x. A turn without a death resets the bonus to one stack next turn: 1.5x, or 1.75x when upgraded. Further deaths build from that stack. There is no bonus before the first death. Active and pending death counts are saved. Osty displays the original Rage icon; the cumulative percentage is displayed rounded down to a whole number, while the damage multiplier retains full precision. This marker is visual only and does not multiply damage again.

Blood Oath is a 0-Energy Uncommon Skill: transform a card in your hand into Blood Feud, then gain 2 (3) Energy. The transformation lasts for this combat only. Blood Feud is a playable 0-Energy Curse with Ethereal and Exhaust. When Exhausted, it applies 9 Doom to all living creatures except Osty. Recovery debt from older saves can still be repaid after combat.

Dark Ritual is a 1-Energy Uncommon Power with Ethereal: at the start of your turn, lose 1 Max HP and Summon 8 (10). It first triggers on your next turn. Each played copy resolves independently and pays its own Max HP cost, which is not refunded after combat. It has its own card portrait and a forbidden sacrificial seal status icon.

Poisoned Draught is a 0-Energy Common Skill with Exhaust: apply 6 (3) Doom to yourself and draw 2 cards. As a new card, it is not subject to the vanilla Doom amplification or backlash rules. It uses custom card art.

Blight Strike now deals 9 (12) base damage plus half your current Doom, rounded down, as a single hit. The native damage preview includes this bonus; Strength, Weak, and other normal modifiers still apply. It no longer inherently applies Doom or backlash, and does not consume your Doom.

Borrowed Body is a 0-Energy Uncommon Skill with Exhaust; upgrading adds Retain. It can only be played when your Doom is at least your current HP, and immediately transfers all your Doom to all enemies, then grants 1 Intangible. Each enemy receives the full amount without the vanilla amplification or backlash rules. It does not take Doom from allies or Osty, and autoplay cannot bypass its condition. It uses custom card art.

Negative Energy Absorption is a 1-Energy Common Skill: remove half of an enemy's Doom, rounded down, and gain that much Block. It does not apply Doom to you or affect other enemies. It has Exhaust; upgrading removes Exhaust.

Reaper Form retains the modified Doom and backlash rules, and also prevents its owner from dying to Doom while the power is active. It does not clear Doom, protect allies, or prevent damage or death from other sources.

## Tests

Run `dotnet test tests/sts2diy.Tests/sts2diy.Tests.csproj`. These checks do not replace in-game combat, multiplayer, or save/load testing.

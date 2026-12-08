# TideHaven – project context (voor AI-assistenten)

Plak dit bovenaan je prompt zodat de AI weet waar het over gaat. Alle antwoorden mogen in het Nederlands; code-commentaar is deels Engels.

## 1. Wat is het
Een **first-person visspel** in een kleine havenstad/eiland ("TideHaven"). De speler loopt rond, praat met NPC's, pakt een hengel op, werpt uit met een krachtbalk, en (nog te bouwen) vangt vissen en beheert een inventory.

## 2. Techniek
- **Unity 6000.6.7f1** (Unity 6), **URP 17.6.0**, platform: Mac/PC, geen VR meer (VR is verwijderd).
- Input: pakket *Input System* 1.20.1 is geïnstalleerd, maar alle scripts gebruiken de **oude `Input.*` API** (`Input.GetKeyDown`, `GetAxisRaw`, `GetMouseButton`). Active Input Handling staat op **Both**.
- UI: **uGUI (`UnityEngine.UI.Text`)**, geen TextMeshPro.
- Taal van het project: Nederlandse namen voor materialen en dialoog; code in C#.
- Git-branch: `Melih` (hoofdbranch: `main`).
- Unity CLI + Unity-plugin voor Claude Code zijn ingesteld (`unity status`, `unity command ...`).

## 3. Mapstructuur (`Assets/`)
| Map | Inhoud |
|---|---|
| `Scenes/` | `GameSCENE` (hoofdscène), `inventory` (testscène voor inventory/oppakken, nog niet gecommit), `InteractionAlgemeen` (oude testscène, inhoud al naar GameSCENE overgezet) |
| `Verbeterde-Movement.unity` | losse scène in `Assets/` met de verbeterde movement |
| `scripts/Player` | PlayerMovement, PlayerCam, MoveCamera, PlayerInteractor, PlayerHand, HeldItemSway |
| `scripts/Items` | PickupItem, FishingCaster, RodAnimator |
| `scripts/NPC` | NpcDialogue, NpcLines (ScriptableObject), DialogueUI |
| `scripts/NPC-Interaction/Interaction` | Interactable (basis voor alles met E) |
| `Dialogue/` | `Mina_Lines`, `Rafi_Lines`, `Bo_Lines`, `Inez_Lines`, `Ada_Lines` (NpcLines-assets) |
| `Prefabs/NPCs` | NPC_Ada, NPC_Bo, NPC_Inez, NPC_Mina, NPC_Rafi |
| `Prefabs/Boats` | CedarRowboat, HarborTug, OffshoreFishingBoat |
| `Prefabs/Fishing` | Bobber (dobber) |
| `3d Models/` | Boats (`TideHavenBoats.fbx`), FishingRods (`Fantasy_Animate_Un.fbx`), Fish (`Coastal Fish.fbx`), Island (`HarborMap.fbx` + prefab), Towns folk (`Townsfolk.blend`), `Fish NPC` (leeg) |
| `Animations/FishingRods` | Animator-controllers `Rod_Tier1` t/m `Rod_Tier7` + DecoMask-masks |
| `Materials/`, `mats/` | Bobber/vislijn-materialen; ~30 materialen voor eiland (Nederlandse namen, bv. "Dakpannen • terracotta", "Water • turquoise") |
| `Settings/` | URP-assets (PC/Mobile renderer, volume profile) |
| `InputSystem_Actions.inputactions` | standaard Input System-asset (wordt niet gebruikt door de scripts) |

## 4. Scripts en hoe ze samenwerken
**Player-opstelling** (in `inventory`-scène als voorbeeld):
`Player` (capsule + Rigidbody + `PlayerMovement`, kinderen `Orientation`, `CameraPos`) · `CameraHolder` (`MoveCamera`) → `Main Camera` (`PlayerCam`, `PlayerInteractor`, `PlayerHand`, `FishingCaster`) → `HoldSocket` (`HeldItemSway`).

- **PlayerMovement**: Rigidbody-beweging met `moveSpeed`, `groundDrag`, `jumpForce`, `jumpCooldown`, `airMultiplier`; spring = Space; ground check via `PlayerHeight` + `whatIsGround`. `IsGrounded` is publiek.
- **PlayerCam / MoveCamera**: muislook (`sensX`, `sensY`), camera volgt `CameraPos`.
- **PlayerInteractor**: ray vanuit camera-midden, `range = 3`, laag "Ignore Raycast" (layer 2) wordt genegeerd. **E** roept `Interactable.Interact()` aan; toont prompt-`Text` (`promptLabel`).
- **Interactable**: `npcName`, `promptFormat` ("Press E to talk to {name}"), `UnityEvent OnInteract`. Basis voor NPC's én oppakbare items.
- **NpcDialogue** (+ `NpcLines` ScriptableObject: `nameColor`, stem-pitch, eerste zin, daarna herhalende zinnen) → `DialogueUI.Instance.Show(...)`: typende tekst (38 tekens/s), stemgeluidjes per NPC, sluit als je >5 m weg loopt.
- **PlayerHand**: houdt het opgepakte item (`Held`) vast aan `holdSocket`; **Q** legt terug (`PutBack`).
- **PickupItem** (vereist `Interactable`): zet prompt op "Press E to pick up {name}". Analyseert de mesh om de greep en de reel-richting te bepalen; `holdPitch/Yaw/Roll`, `gripHeight`. Bij oppakken: colliders uit, layer → Ignore Raycast; `ReturnToOrigin()` zet alles terug.
- **HeldItemSway**: sway op muis, loop-bob, strafe-lean, spring/land-offset, idle-ademhaling voor vastgehouden item.
- **FishingCaster** (statemachine `Idle → Charging → WindUp → Flying → Landed → Reeling`): linkermuis ingedrukt houden = krachtbalk (`chargeTime 1.2s`), hengel kantelt naar achteren (`windBackAngle`), loslaten = zwaai + dobber (`bobberPrefab`) werpen met parabool (`minSpeed 6`–`maxSpeed 17`, `launchAngle 22°`, `gravity`); `LineRenderer`-vislijn die doorhangt na landen; nogmaals klikken haalt binnen (`reelSpeed`). De zee heeft een collider zodat de dobber op het water landt.
- **RodAnimator**: triggers `Cast, Bite, HookSet, ReelFight, Release` op de Animator van de hengel; links-klik = Cast; debugtoetsen 1–5 (`debugKeys`, uit te zetten als het echte vissysteem er is).

**Besturing nu:** WASD lopen · Spatie springen · muis kijken · E interactie/oppakken/praten · Q item terugleggen · linkermuis (vasthouden) hengel uitwerpen · 1–5 debug-animaties.

## 5. Stand van zaken
**Werkt:** lopen/kijken, NPC-dialoog met 5 NPC's (Rafi, Bo, Inez, Ada, Mina), hengel oppakken en vasthouden, uitwerpen met dobber en lijn, eiland met boten, hengel-animaties (7 tiers).
**Inventory (in `inventory`-scène):** `scripts/Inventory/Inventory.cs` + `Slot.cs`. 3 hotbar-slots (1/2/3 kiezen, geselecteerd item zit in je hand), 10 inventory-slots (Y open/dicht), slepen tussen slots, uit de inventory slepen = op de grond leggen, Q = terug naar waar je het vond. `PickupItem` heeft `icon` (Sprite) en `stackable`; iconen in `Assets/Icons`. Canvas `InventoryUI` + `EventSystem` staan in de scène. Hengel-debugtoetsen (RodAnimator.debugKeys) staan daar uit.
**Nog niet gebouwd:** vissen vangen (bijt/haak/reel-minigame), vissen-items/data, economie/winkel, opslaan, geluid/muziek, menu. Inventory nog niet in GameSCENE.
**Verwijderd/oud:** VR (XR Toolkit/OpenXR/handen), CamereControllerFPS, NewMonoBehaviourScript, TutorialInfo, 7 inactieve NPC's.

## 6. Bekende problemen / aandachtspunten
- `Packages/manifest.json` bevat kapotte regel `com.coplaydev.unity-mcp` met pad `/Users/z/Downloads/...` (bestaat niet) → moet verwijderd of gerepareerd worden.
- Scripts gebruiken oude Input API; bij een overstap naar nieuwe Input System moeten alle scripts aangepast worden.
- `PickupItem` is nu hengel-specifiek (zoekt reel/tip); voor andere items (vissen, spullen) moet het algemener.
- Niet gecommit: `GameSCENE.unity`, `inventory.unity(.meta)`, `manifest.json`, `packages-lock.json`.
- Modellen zijn groot (~101 MB); `PickupItem` vereist Read/Write op de mesh voor exacte greep.

## 7. Tips voor betere prompts aan een AI
Geef erbij:
1. Wat je wilt bouwen en **in welke scène** (`GameSCENE` of `inventory`).
2. Dat het Unity 6 + URP + oude Input API + uGUI `Text` is.
3. Welke bestaande scripts hergebruikt moeten worden (bv. "gebruik `Interactable` en `PlayerHand`, maak geen nieuw interactiesysteem").
4. Gewenst gedrag in toetsen/stappen (bv. "Tab opent inventory, 10 slots, vis wordt automatisch toegevoegd bij vangst").
5. Stijl: korte scripts, publieke velden met `[Tooltip]`, comments in het Engels, geen extra packages.

Voorbeeldprompt:
> Ik werk in Unity 6 (URP, oude Input API, uGUI Text) aan een first-person visspel (TideHaven). Bestaand: `Interactable` (E-interactie met UnityEvent), `PlayerHand` (houdt item vast, Q = terugleggen), `PickupItem`, `FishingCaster` (werpt dobber uit, staten Idle→Charging→WindUp→Flying→Landed→Reeling). Bouw een inventory met 10 slots (Tab opent/sluit), `ItemData` ScriptableObject (naam, icoon, stackable), en laat een gevangen vis toevoegen zodra `FishingCaster` in `Reeling` klaar is. Geef complete C#-scripts en vertel welke componenten ik in de editor moet koppelen.

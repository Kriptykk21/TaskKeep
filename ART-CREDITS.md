# Art credits

## Medieval City Builder Pack

**Graphics created by Penzilla Design.**

- Asset pack: Medieval City Builder Pack by Penzilla Design (bought on itch.io)
- Licence: royalty-free for one project per purchase. Credit to Penzilla Design is required.
- Used in: the town and building pictures of TaskKeep (`src/TaskKeep.Web/wwwroot/images/buildings/`)

### Changes made to the original art

The licence allows changes as long as they are credited and documented. These are the changes made for TaskKeep:

1. **Resized** to 42% of the original size and placed on a 420 x 400 px transparent canvas, aligned to the bottom.
2. **Converted** from PNG to WebP (quality 88) to keep the app small on phones.
3. **Renamed** to the pattern `<building>-<level>.webp` (for example `farm-3.webp`).
4. **Market levels 3 to 5 are combined images** made from several pack pieces:
   - Level 3: market stand + bread
   - Level 4: market stand + bread, plus a market table with apples
   - Level 5: the same as level 4, plus a second market table with fish
5. **Grass background (`grass-pattern.webp`)** is a small repeating picture cut out of a field of the pack's grass tiles, scaled down to 256 × 128 px.
6. **Library pictures (`library-1.webp` … `library-5.webp`)** are five of the pack's cream-coloured houses, resized and placed exactly like the other buildings (point 1).
7. **Trees, bushes, rocks and lake plants (`nature/`)** are pack pictures resized (trees 80%, bushes and plants 75%, rocks 55%), placed bottom-centred on a 256 × 300 px transparent canvas, converted to WebP and renamed (`tree-0.webp` …).
8. No colours, outlines or shapes of the original art were changed, except for the villager houses and the Bank (see below).

The big lake (`nature/lake.webp`) is not from the pack: it was drawn for TaskKeep in a matching style.

## Advisor portrait

Aldric, the royal steward (`src/TaskKeep.Web/wwwroot/images/advisor/advisor-wizard.png`), is original pixel art drawn for TaskKeep. It is not from any asset pack, so it is included in this repository. The file holds three frames side by side: normal, mouth open (talking) and eyes closed (blinking).

### Which pack image is used for each level

| Building   | Level 1        | Level 2      | Level 3                    | Level 4                         | Level 5          |
|------------|----------------|--------------|----------------------------|---------------------------------|------------------|
| Farm       | Hay            | Barn         | Herbalist                  | Farm house                      | Mill             |
| Tavern     | House (clay)   | House (clay, timber) | House (stone base, timber) | House (two storeys, stone + timber) | Tavern     |
| Blacksmith | Ruin           | Hunter's lodge | House (yellow, stone base) | House (yellow, two storeys, stone) | Blacksmith    |
| Market     | Market table   | Market stand | Stand + bread (combined)   | + apples table (combined)       | + fish table (combined) |
| Castle     | Wooden tower base | Wooden tower | Clay tower              | Stone tower                     | Stone tower with roof |
| Library    | Cream house 01 | Cream house 02 | Cream house 07           | Cream house 03                  | Cream house 04   |

The six villager houses (`house-1.webp` to `house-6.webp`) are the pack's cream and clay houses with new colours for the roofs and walls.

The Bank (`bank-1.webp` to `bank-5.webp`) is made from the pack's market table and houses, with blue roofs, and a chest and coin signs drawn for TaskKeep.

## Villagers

The six villagers (`src/TaskKeep.Web/wwwroot/images/villagers/villagers.png`) are original drawings made for TaskKeep, in a style that matches the buildings. They are not from any asset pack, so they are included in this repository. The file has one row per villager and three columns: standing, left foot, right foot. The smoke, birds, lights and fireflies are drawn with CSS and SVG.

## The player's character

The character is drawn in code (`AvatarFigure.razor`), as layers of SVG shapes in the style of the villagers. It is original and not from any asset pack.

## Roads

The roads are drawn in code (`src/TaskKeep.Web/Components/RoadLayer.razor`), not taken from the pack. Turned buildings are the pack's pictures, mirrored by the app while it runs. The app also draws every building at a size that fits on its tile.

## Ponds, fishing rods and birds

These are original drawings in code too (`WaterLayer.razor`, `TownLife.razor` and `Birds.razor`).

## Loading screen

The pictures of the loading screens (`src/TaskKeep.Web/wwwroot/images/loading/`) are original drawings made for TaskKeep: the castle snail for the day and the stained glass window for the night. They are not from any asset pack, so they are included in this repository.

The letters in the two titles are drawn from the fonts UnifrakturCook and Cinzel, which are both free under the SIL Open Font License.

## Sounds

All sound effects (coins, building, upgrades, the focus timer's bell, …) are made in code with the Web Audio API in `wwwroot/js/taskkeep.js`. No sound files or sound packs are used, so there is nothing to credit or licence.

The same goes for the music: the seven songs were written for TaskKeep and are played by the code. They are not based on an existing song.

### About the files in this repository

The building pictures are **not** included in this public repository, because the licence of the pack does not allow sharing the files. They are kept in a private repository and are only added to the finished app when it is published. Please buy the pack from Penzilla Design if you want to use the art.

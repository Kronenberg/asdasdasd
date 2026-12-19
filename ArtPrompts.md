# Список ассетов и промпты (стиль: уютный пиксель-арт)

Всего **55 картинок**: 19 для «Solar System» (из них 10 для Space Mission) и 36 для «Earth's Treasures».
Фоны и элементы интерфейса (кнопки, панели, искры) я делаю в коде, генерировать их не нужно.

## Как генерировать

- Leonardo: модель Phoenix или Lucid Origin, стиль **Pixel Art** (если есть), соотношение **1:1**.
  Исключение: Сатурн генерируй в **3:2**, потому что у него широкие кольца.
- Один предмет на одну генерацию. Не делай листы с несколькими предметами: так стиль держится стабильнее.
- Фон убери кнопкой **Remove Background** в Leonardo. Сохрани в **PNG**.
- Если в серии получилась удачная картинка, используй её как **Image Guidance / Style Reference** для следующих. Тогда все предметы будут выглядеть как из одной игры.

**Negative prompt** (для всех картинок):
```
realistic, photo, 3D render, smooth gradients, blurry, text, letters, watermark, logo, multiple objects, cropped, background scenery, shadow on background
```

## Куда класть файлы

Имя файла = **id** из таблиц ниже, регистр важен.

| Что | Папка | Пример |
|---|---|---|
| Планеты и Солнце | `Assets/Resources/Planets/` | `Assets/Resources/Planets/Mars.png` |
| Предметы, камни, шаги | `Assets/Resources/Items/` | `Assets/Resources/Items/basalt.png` |

Игра сама подхватит файл вместо моей временной картинки, код менять не нужно.
Если файла нет, остаётся моя заглушка, поэтому картинки можно добавлять по одной.

---

## 1. Solar System: 9 картинок → `Assets/Resources/Planets/`

| id (файл) | Что нарисовать |
|---|---|
| `Sun` | тёплое улыбающееся солнце |
| `Mercury` | маленькая серая планета с кратерами |
| `Venus` | жёлто-кремовая планета в облаках |
| `Earth` | голубая планета с зелёными материками и белыми облаками |
| `Mars` | красная пыльная планета с кратерами |
| `Jupiter` | большая планета в бежево-оранжевую полоску с красным пятном |
| `Saturn` | жёлтая планета с широкими кольцами (**3:2**) |
| `Uranus` | бледно-голубая планета, немного наклонённая |
| `Neptune` | тёмно-синяя планета с завитками ветра |

### ComfyUI (Z-Image Turbo) — основной вариант

Размер: **1024 × 1024**, Сатурн **1248 × 832**. batch_size 4, steps 8, cfg 1.0.
Негативный промпт при cfg 1.0 не работает, поэтому всё нужное и ненужное уже прописано в самом промпте.
Каждый промпт = описание планеты + общий «хвост» стиля (низкое разрешение, объём, тень с дизерингом, контур в 1 пиксель). Копируй строку целиком.

**После генерации** картинка идёт в игру как есть. Скрипт [Design/tools/cutout.py](Design/tools/cutout.py) только убирает белый фон и обрезает пустые поля; пиксели, цвета и размер не меняются. Для Сатурна запускай его с `holes=1`, чтобы вычистить фон между планетой и кольцами.
Самый точный способ попасть в стиль: вырезать похожую планету из `Design/reference/03-planet-order.jpg`, подать её в KSampler через **VAE Encode** вместо пустого латента и поставить **denoise ≈ 0.55**.

```
The Sun with a sleepy kawaii face: gently closed curved eyes, a small content smile and soft pink blush cheeks, a warm golden yellow body with orange shading and an even ring of short chunky triangular orange and gold rays. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
The small planet Mercury in cool stone grey, covered with lighter and darker grey craters of different sizes. The planet has no face. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
The planet Venus with swirling horizontal bands of cream, sand and soft orange clouds. The planet has no face. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
The planet Earth with bright blue oceans, green continents and a few small soft white clouds. The planet has no face. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
The planet Mars in rusty red-orange with darker red dusty patches and a few small round craters. The planet has no face. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
The giant planet Jupiter with horizontal stripes in cream, beige, tan and soft orange, and one oval reddish-orange Great Red Spot in the lower half. The planet has no face. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
The planet Saturn, a golden beige sphere with faint horizontal stripes, surrounded by wide flat tilted rings in pale gold and tan that pass in front of the planet at the bottom and behind it at the top, the whole ring visible from end to end and not cropped, wide horizontal composition. The planet has no face. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
The planet Uranus in smooth pale cyan and turquoise with very subtle bands, tilted on its side, with one thin faint ring crossing it almost vertically. The planet has no face. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
The planet Neptune in deep cobalt blue with lighter blue bands and a few white wispy wind streaks. The planet has no face. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. A round sphere with volume: lit from the top-left with a small bright highlight, a dark shadow crescent on the right side shaded with checkerboard dithering. Rich surface texture made of pixel clusters. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

### Leonardo (старый вариант, по одному на строку)
```
the Sun, warm glowing star with soft rays, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
planet Mercury, small grey planet with craters, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
planet Venus, pale yellow cream planet covered in swirling clouds, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
planet Earth, blue oceans with green continents and white clouds, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
planet Mars, red dusty planet with small craters, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
planet Jupiter, big planet with beige and orange stripes and a red spot, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
planet Saturn, golden planet with wide tilted rings, whole rings visible, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
planet Uranus, pale cyan planet slightly tilted with a thin faint ring, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
planet Neptune, deep blue planet with white wind swirls, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
```

---

## 2. Earth's Treasures: 36 картинок → `Assets/Resources/Items/`

### 2a. Природное (9) — режим «Natural or Made?»
| id | Что нарисовать |
|---|---|
| `wood` | бревно или чурбачок с годичными кольцами |
| `stone` | серый камень |
| `sand` | кучка песка |
| `seawater` | волна морской воды |
| `oil` | капля чёрной нефти |
| `ironore` | рыжевато-бурый камень с металлическими вкраплениями |
| `salt` | горка белых кристаллов соли |
| `cotton` | веточка хлопка с пушистыми коробочками |
| `clay` | комок рыжей глины |

### 2b. Сделано человеком (8) — режим «Natural or Made?»
| id | Что нарисовать |
|---|---|
| `glass` | стеклянная банка |
| `plastic` | пластиковая бутылка |
| `paper` | стопка листов бумаги |
| `brick` | красный кирпич |
| `nail` | стальной гвоздь (используется и в режиме с лампочкой) |
| `tshirt` | футболка |
| `coin` | монета (используется и в режиме с лампочкой) |
| `concrete` | бетонный блок |

### 2c. Камни Израиля (6) — режим «Rock Detective»
Здесь важна точность: ребёнок узнаёт камень по описанию в загадке.
| id | Что нарисовать |
|---|---|
| `basalt` | тёмно-серый, почти чёрный камень с маленькими дырочками |
| `limestone` | светлый бежевый камень (как иерусалимский) |
| `chalk` | очень белый мягкий камень |
| `granite` | розово-серый камень в крапинку из чёрных, белых и розовых кристаллов |
| `flint` | коричневый блестящий камень с острыми сколами |
| `kurkar` | песочно-жёлтый пористый камень из склеенных песчинок |

### 2d. Режим «Light the Bulb» (8)
| id | Что нарисовать |
|---|---|
| `foil` | скомканная алюминиевая фольга |
| `copper` | моток медной проволоки |
| `spoon` | стальная ложка |
| `paperclip` | скрепка |
| `plasticspoon` | оранжевая пластиковая ложка |
| `stick` | деревянная палочка |
| `marble` | стеклянный шарик |
| `eraser` | розовый ластик |

### 2e. Шаги добычи соли (5) — режим «Salt from the Sea»
| id | Что нарисовать |
|---|---|
| `step_pump` | море и труба, по которой вода течёт в мелкий бассейн |
| `step_sun` | солнце над бассейном, от воды идёт пар |
| `step_crystals` | белые кристаллы соли на дне высохшего бассейна |
| `step_collect` | маленький жёлтый трактор собирает горку соли |
| `step_pack` | пачка соли в упаковке |

Промпты (по одному на строку, порядок как в таблицах):
```
a small log of wood with tree rings, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a grey stone, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a small pile of golden sand, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a blue sea water wave, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a big glossy drop of black crude oil, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a chunk of reddish-brown iron ore rock with shiny metal bits, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a small heap of white salt crystals, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a cotton plant branch with fluffy white cotton bolls, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a soft lump of orange-brown clay, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
an empty glass jar, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a plastic water bottle, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a small stack of white paper sheets, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a red clay brick, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a steel nail, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a colorful kids t-shirt, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a shiny gold coin, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a grey concrete block, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a dark grey almost black basalt rock with many tiny holes, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a light beige limestone rock, smooth and pale, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a very white soft chalk rock, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a speckled granite rock with pink, white and black crystals, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a brown glossy flint stone with sharp chipped edges, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a sandy yellow porous sandstone rock made of sand grains, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a crumpled ball of aluminum foil, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a coil of copper wire, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a shiny steel spoon, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a metal paper clip, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
an orange plastic spoon, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a wooden stick, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a green glass marble, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a pink rubber eraser, single game item icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a pipe pumping sea water into a shallow pool, small scene icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
the sun shining over a shallow pool with steam rising from the water, small scene icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
white salt crystals on the bottom of a dried pool, small scene icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a small yellow tractor collecting a pile of white salt, small scene icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
a package of table salt, small scene icon, cozy lo-fi pixel art, soft pastel palette, chunky pixels, gentle dithering, dark outline, centered, plain flat white background, no text
```

---

## 3. Space Mission: 10 картинок → `Assets/Resources/Items/`

| id | Что нарисовать |
|---|---|
| `oxygen` | голубой баллон с кислородом |
| `water` | пакет или бутылка воды для космоса |
| `spacefood` | пакет космической еды |
| `spacesuit` | белый скафандр со шлемом |
| `umbrella` | красный зонтик |
| `kite` | розовый воздушный змей |
| `fishingrod` | удочка |
| `flipflops` | жёлтые шлёпанцы |
| `asteroid` | серый бугристый астероид с кратерами |
| `rocket` | бело-красная ракета, **нос смотрит вправо**, генерировать в **2:1** |

### ComfyUI (Z-Image Turbo): промпты

Настройки те же, что для планет: steps 8, cfg 1.0, res_multistep, simple. Предметы **1024×1024**, ракета **1344×672** (2:1).
После генерации файлы кладутся как есть, только убирается белый фон: `uv run -q --with pillow python Design/tools/cutout.py <вход> Assets/Resources/Items/<id>.png`.

**`oxygen`**
```
A chunky sky-blue oxygen tank for an astronaut, a rounded metal cylinder standing upright with a silver valve and a small round pressure gauge on top, a white stripe around the middle. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`water`**
```
A space water pouch for astronauts: a soft rounded transparent-blue plastic bag filled with water, a small white drinking straw with a clip at the top, gentle wave pattern inside. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`spacefood`**
```
A pack of astronaut space food: a puffy rounded foil pouch in warm orange with a small window showing colorful food pieces and a little fork icon, the top folded and sealed. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`spacesuit`**
```
A cute chunky astronaut space suit without a person inside, standing front view: a round helmet with a glossy dark blue visor, a pale grey-lavender suit with an orange chest control panel, puffy arms, thick gloves and boots. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`umbrella`**
```
An open red umbrella seen from the side, a rounded dome canopy with soft pink panel stripes and a curved wooden handle. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`kite`**
```
A pink diamond-shaped kite with a cross of light wooden sticks, a long wavy tail with small colorful bows. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`fishingrod`**
```
A wooden fishing rod placed diagonally, a round reel with a crank near the handle, a thin line hanging from the tip with a small red and white float. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`flipflops`**
```
A pair of bright yellow beach flip-flops seen from above, side by side, with orange straps and a small flower on one of them. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`asteroid`**
```
A lumpy grey-brown space asteroid rock with an irregular potato shape, covered with round craters of different sizes and small pebbles of lighter grey. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 48x48 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Chunky cute rounded proportions with volume: lit from the top-left with a small bright highlight, shadow on the lower right shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling about half of the image, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

**`rocket`** (1344×672; пламя игра рисует сама, поэтому в промпте его нет)
```
A cute chunky cartoon space rocket seen from the side, lying horizontally with its nose pointing to the right: a rounded cream-white body, a red pointed nose cone, a round light-blue porthole window with an indigo rim, two red fins at the back on the left, a small dark nozzle at the left end, no fire and no smoke. Retro 16-bit pixel art sprite in the style of a SNES game, low resolution like a 64x32 pixel sprite scaled up, every pixel is a large crisp square block, no anti-aliasing, no smooth lines. Soft volume: lit from the top with a small bright highlight, shadow along the bottom shaded with checkerboard dithering. A one-pixel dark indigo outline. Warm, slightly muted colors of a cozy dusk-themed kids game. A single object centered in the frame, filling most of the width, fully visible, on a plain flat pure white background. No text, no letters, no stars, no sparkles, no scenery, no drop shadow, no glow on the background.
```

---

## 4. Карта путешествия (концепт экрана, 16:9 → 1344×768)
Макет экрана, а не ассет: как может выглядеть карта уровней в стиле карты мира из Mario.
Интерфейс (Back, звёзды) игра нарисует сама, поэтому в промптах его **нет**: так генератор не захламляет картинку.
Генерировать строго в **1344×768** (горизонтально).

**A. «Маленькая планета»** (рекомендую): весь путь идёт по крошечной круглой планете, как у Маленького принца
```
A level-select overworld map shaped like a tiny round planet floating in the middle of a starry dusk sky, seen from the side like a small diorama, inspired by the overworld maps of classic Super Mario games. A cream-colored dotted pixel path winds around the curved surface of the little planet and then spirals up off it into space. On the planet surface along the path: a hill with blue crystal caves, a small mine entrance with a wooden cart full of gold nuggets, grey boulders, a white salt shore by a tiny pink lake, pine trees and a small domed observatory with warm windows. Where the path leaves the planet it becomes a trail of floating asteroid stepping stones leading to a small moon, a ringed Saturn and a red Mars hanging in the sky. Along the whole path sit round level dots like in a Mario world map: golden glowing dots for finished levels, one bigger dot with a soft golden glow where a cute small astronaut cat stands with a tiny flag, and pale lavender dots further ahead. A little rocket stands on a launch pad on top of the planet. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo night sky, lavender and periwinkle clouds, peach-pink glow near the horizon, warm golden accents, twinkling 4-point pixel sparkles. All objects have a thin dark indigo pixel outline and a soft top-left highlight. One single continuous scene filling the whole frame, no panels, no split screen, no borders, no frames, no user interface, no text. Calm, magical, very readable, kids game for ages 10-11.
```

**B. «Карта мира, как в Mario»**: одна сцена сверху под углом, острова соединены тропинкой
```
A top-down three-quarter view overworld map of a small fantasy archipelago at dusk, inspired by the world map of Super Mario World on the SNES. A cream-colored dotted pixel path with little round level dots connects several islands across a calm sea that reflects the sunset. The first island is the Earth's Treasures world: crystal caves glowing blue, rocky hills, a mine entrance with a cart of gold nuggets and white salt flats by the shore. A wooden bridge leads to the next island with a launch pad and a small rocket. From the rocket a sparkling dotted trail rises into the sky and continues across floating cloud islands and asteroid rocks toward a big ringed planet and a crescent moon at the top of the scene. A cute small astronaut cat stands on one glowing golden level dot with a tiny flag; finished level dots are golden, future ones are pale lavender, a far misty island has a small padlock. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo night sky, lavender and periwinkle clouds, peach-pink glow near the horizon, warm golden accents, twinkling 4-point pixel sparkles. All objects have a thin dark indigo pixel outline and a soft top-left highlight. One single continuous scene filling the whole frame, no panels, no split screen, no borders, no frames, no user interface, no text. Calm, magical, very readable, kids game for ages 10-11.
```

**C. «Созвездия»**: уровни — это звёзды, а путь — линия созвездия
```
A level-select map drawn as a magical night sky full of constellations, seen above a calm pixel landscape at dusk. The path is a glowing golden dotted line that connects bright star-shaped level points like a constellation, curving from the lower left, over a hill with crystal caves and a small mine with a cart of gold nuggets, up across the sky past a ringed planet, a red Mars and a crescent moon, toward a spiral galaxy in the upper right. Finished level stars shine gold, the current star glows brightly with a cute small astronaut cat sitting on it, future stars are pale lavender, the last part of the line fades into soft mist. At the bottom: hills, pine trees, a lake reflecting the stars and a small domed observatory with warm windows. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo night sky, lavender and periwinkle clouds, peach-pink glow near the horizon, warm golden accents, twinkling 4-point pixel sparkles. All objects have a thin dark indigo pixel outline and a soft top-left highlight. One single continuous scene filling the whole frame, no panels, no split screen, no borders, no frames, no user interface, no text. Calm, magical, very readable, kids game for ages 10-11.
```

**D. Концепт-арт всего экрана «Science»** (вся программа на одной карте, с интерфейсом)
```
Full-screen concept art of the main world map of a cozy educational science game for kids, wide 16:9 landscape, one single continuous scene. A big cozy valley at dusk seen from slightly above, like the overworld map of a classic Super Mario game, where every landmark is a different science mini-game, all connected by one winding cream-colored dotted path with round level dots. Along the path, from the lower left to the upper right: a small domed observatory with a telescope and a rocket on a launch pad, from which a sparkly trail rises into the sky toward a ringed planet and a red Mars (Space world); a rocky hill with glowing blue crystal caves, a mine entrance with a wooden cart full of gold nuggets and white salt flats by a pink lake (Earth's Treasures world); a cozy workshop with big turning gears, a conveyor belt and stacks of glass, plastic and metal (Technology and materials world); a giant friendly greenhouse with a water tower and a little rain cloud above it (Life and water world); and a windmill with solar panels next to a lighthouse shining a soft beam of light (Energy and light world). Some far landmarks are still hidden in soft lavender mist with a small padlock. Finished level dots are golden with tiny stars, the current one glows softly and a cute small astronaut cat stands on it with a tiny flag, future dots are pale lavender. Minimal game UI on top: a cream rounded pixel banner with the word "Science" at the top center, a small lavender "Back" chip at the top left and a lavender chip with a gold star at the top right. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo sky with a spiral galaxy and a shooting star, lavender and periwinkle clouds, peach-pink glow near the horizon, warm golden accents, twinkling 4-point pixel sparkles. All objects have a thin dark indigo pixel outline and a soft top-left highlight. UI panels are cream and lavender rounded pixel rectangles with a dark indigo border. Calm, magical, rich in detail but very readable, kids game for ages 10-11.
```

### Двухуровневая карта (выбранная схема)
Карта мира «Science»: на ней 5 тем-построек. Нажатие на постройку открывает карту темы с 8–10 уровнями.

**E. Карта мира «Science»** (5 тем, у каждой значок прогресса)
```
Full-screen concept art of the world map of a cozy educational science game for kids, wide 16:9 landscape, one single continuous scene. A big cozy valley at dusk seen from slightly above, like the overworld map of a classic Super Mario game. Five big landmark buildings, each one a science topic, spread across the valley and connected by one winding cream-colored dotted path: on the lower left a domed observatory with a telescope and a small rocket beside it, a sparkly trail rising from it to a ringed planet in the sky (Space); a rocky hill with glowing blue crystal caves and a mine entrance with a cart of gold nuggets (Earth's Treasures); a cozy workshop with big turning gears and a conveyor belt (Technology); a large glass greenhouse with a water tower and a small rain cloud above it (Life and Water); a windmill with solar panels next to a lighthouse with a soft beam (Energy and Light). Each landmark has a small cream rounded pixel badge floating above it with a gold star and a progress count, and a thin golden progress ring. The observatory badge glows as the current topic and a cute small astronaut cat with a tiny red flag stands on the path in front of it. The last two landmarks are partly covered by soft lavender mist with a small padlock badge. Minimal game UI: a cream rounded pixel banner with the word "Science" at the top center, a small lavender "Back" chip at the top left and a lavender chip with a gold star at the top right. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo sky, lavender and periwinkle clouds, peach-pink glow near the horizon, warm golden accents, twinkling 4-point pixel sparkles. All objects have a thin dark indigo pixel outline and a soft top-left highlight. UI panels are cream and lavender rounded pixel rectangles with a dark indigo border and a slightly darker bottom edge. Calm, magical, rich in detail but very readable, kids game for ages 10-11.
```

**F. Карта темы «Космос»** (10 уровней от Земли к звёздам: чем выше, тем сложнее)
```
Full-screen concept art of a level map for the Space topic of a cozy educational science game for kids, wide 16:9 landscape, one single continuous scene. The journey goes from the ground into deep space from left to right: on the far left at the bottom, a grassy hill at dusk with pine trees, a lake and a small domed observatory with warm windows and a rocket on a launch pad; a cream-colored dotted path starts there, climbs through soft lavender clouds and then continues across space as a trail of floating asteroid stepping stones and small glowing platforms, passing a crescent moon with craters, a red Mars, a big striped Jupiter and a ringed Saturn, and ends on the far right high up in the sky at a sparkling spiral galaxy with a big golden crown-shaped final level. The sky gets darker and more starry from left to right. Ten round level buttons sit along the path, each like a cream pixel coin with a dark indigo outline and a small pixel icon inside: a row of planets, a magnifying glass, a question mark, a star and a planet, nested circles, a telescope, a table, a rocket. Finished levels on the left are golden with three small gold stars above them, the current level glows softly with golden light and a cute small astronaut cat with a tiny red flag stands on it, the next levels are pale lavender, the far ones have a tiny padlock. Minimal game UI: a cream rounded pixel banner with the word "Space" at the top center, a small lavender "Back" chip at the top left and a lavender chip with a gold star and "14 / 30" at the top right. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo sky, lavender and periwinkle clouds, peach-pink glow near the horizon, warm golden accents, twinkling 4-point pixel sparkles. All objects have a thin dark indigo pixel outline and a soft top-left highlight. UI panels are cream and lavender rounded pixel rectangles with a dark indigo border and a slightly darker bottom edge. Calm, magical, rich in detail but very readable, kids game for ages 10-11.
```

### Изометрический вариант: парящие острова
**G. Концепт-арт карты мира из парящих островов**
```
Full-screen concept art of the world map of a cozy educational science game for kids, wide 16:9 landscape. Cozy isometric pixel art diorama, 2:1 isometric view at a 30 degree angle, every object seen from the same isometric angle. Five small floating islands hang in a dreamy dusk sky, each island a science topic, with a cutaway of layered soil, rocks and dangling roots underneath, connected by glowing cream-colored dotted paths and little wooden rope bridges. The biggest island in front is the Space island: a domed observatory with a telescope, a small rocket on a launch pad and a spiral path of stepping stones rising from it into the stars toward a ringed planet. Next to it, a rocky island with glowing blue crystal caves, a mine entrance and a cart of gold nuggets (Earth's Treasures); a workshop island with big gears and a conveyor belt (Technology); a green island with a glass greenhouse, a water tower and a small rain cloud (Life and Water); and a far island with a windmill, solar panels and a lighthouse (Energy and Light), half hidden in soft lavender mist with a small padlock. Small round level dots run along the paths; a cute small astronaut cat with a tiny red flag stands on the Space island. Each island has a small cream rounded pixel badge with a gold star above it. Retro 16-bit pixel art, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo sky with a spiral galaxy and a shooting star, lavender and periwinkle clouds below the islands, peach-pink glow near the horizon, warm golden lights in the windows, twinkling 4-point pixel sparkles. All objects have a thin dark indigo pixel outline and a soft top-left highlight. Calm, magical, rich in detail but very readable, kids game for ages 10-11, lots of empty sky around the islands.
```

**G-скетч. Быстрый карандашный набросок той же идеи** (чтобы сначала проверить композицию)
```
Rough concept sketch of a video game world map: five small floating islands in the sky in isometric 2:1 view, connected by dotted paths and little rope bridges. The biggest island in front has a domed observatory, a small rocket and a spiral path of stepping stones rising into the stars toward a ringed planet. Other islands: crystal caves with a mine cart, a workshop with big gears, a greenhouse with a water tower and a rain cloud, a windmill with a lighthouse half hidden in clouds. Small circles for levels along the paths, a tiny cat with a flag. Loose pencil and ink sketch on warm off-white paper, light lavender and soft golden watercolor wash in a few places, game design concept page, clean readable composition, lots of empty space.
```

### Карта внутри темы: «Космос» на ~30 уровней
Идея: путь идёт по самой Солнечной системе. Каждая остановка — планета, вокруг которой по орбите стоят 5 уровней, как маленькие луны.
Порядок: Земля и Луна → Марс → пояс астероидов → Юпитер → Сатурн → галактика (финал). Карта прокручивается вбок, сложность растёт с расстоянием от Земли.
Генерировать **широкой панорамой 1536×640** (или 1792×768): так видно, что карта длинная и листается.

**H. Концепт-арт карты темы «Космос»**
```
Wide panoramic concept art of a scrolling level map for the Space topic of a cozy educational science game for kids, one single continuous scene. The map is a journey through the Solar System from left to right. On the far left, a small cozy isometric floating island of Earth with a domed observatory, pine trees and a rocket on a launch pad. From the rocket a glowing cream-colored dotted rocket trail curves through space and visits one stop after another: the grey Moon with craters, a red Mars with a tiny rover on a floating rock platform, a busy asteroid belt with stepping-stone asteroids, a huge striped Jupiter with its red spot, a ringed Saturn, and at the far right a sparkling spiral galaxy with a big golden crown-shaped final level. Around each planet five small round level buttons sit on a thin dotted orbit ring like little moons, each a cream pixel coin with a dark indigo outline and a small pixel icon inside. Finished levels near Earth are golden with three tiny gold stars, the current level glows softly with golden light and a cute small astronaut cat with a tiny red flag floats next to it in a little bubble helmet, the next levels are pale lavender, the far ones on the right are dim with tiny padlocks and soft lavender nebula mist. The sky gets deeper and more starry from left to right, with faint constellations, a shooting star and soft pink and lavender nebula clouds. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo and dusty purple space, lavender and periwinkle nebula, peach-pink glow behind Earth, warm golden accents, twinkling 4-point pixel sparkles. All objects have a thin dark indigo pixel outline and a soft top-left highlight. Calm, magical, rich in detail but very readable, kids game for ages 10-11, clear empty space between the planet stops.
```

### Изометрический вариант карты «Космос» (карта в карте)
Тот же язык, что у карты мира: **парящие изометрические острова**, только это уже куски камня в открытом космосе.
6 остановок × 5 уровней = **30 уровней**. Каждая остановка — свой остров-астероид с планетой за ним:
1. **Земля и Луна** — стартовая площадка с ракетой (уровни 1–5)
2. **Марс** — красный остров с марсоходом и куполами базы (6–10)
3. **Пояс астероидов** — цепочка мелких камней, по которым прыгают (11–15)
4. **Юпитер** — космическая станция на ледяном острове-спутнике (16–20)
5. **Сатурн** — остров прямо на кольце, телескоп (21–25)
6. **Галактика** — финальный остров с порталом и золотой короной (26–30)

На каждом острове 5 круглых площадок-уровней, тропинка вьётся по острову и по мостику переходит на следующий.
Карта **листается вбок** (примерно 2,5 экрана), камера открывается на текущем уровне. Если уместить все 30 на один экран, кнопки станут слишком мелкими для пальца на телефоне.
Генерировать **широкой панорамой 1792×768** (или 1536×640).

**I. Концепт-арт: изометрическое космическое путешествие**
```
Wide panoramic concept art of a scrolling level map for the Space topic of a cozy educational science game for kids, one single continuous scene. Cozy isometric pixel art diorama, every object seen from the same three-quarter isometric angle from slightly above. Six small floating rock islands drift in deep space from left to right, like a chain of asteroids, each with a cutaway of grey and purple rock underneath, small floating pebbles below and a big planet glowing behind it. They are joined by glowing cream-colored dotted paths, little rope bridges and stepping-stone asteroids. Island 1 on the far left: a grassy launch base with a domed observatory and a cream-and-red rocket on a launch pad, the blue Earth and the grey Moon behind it. Island 2: red Martian rock with a tiny rover, small white dome habitats and dust, red Mars behind it. Island 3: a cluster of small asteroids with craters, hopped across by the path. Island 4: an icy moon island with a small space station and a satellite dish, huge striped Jupiter with its red spot behind it. Island 5: a rocky island resting on the bright rings of Saturn, with a big telescope. Island 6 on the far right: a sparkling crystal island with a glowing portal and a big golden crown, a spiral galaxy behind it. On every island a winding path visits five round level platforms, each a cream pixel coin with a dark indigo outline. Finished levels near Earth are golden with three tiny gold stars, the current level glows softly with golden light and a cute small astronaut cat with a tiny red flag stands next to it, the next levels are pale lavender, the far islands on the right are dim with tiny padlocks and soft lavender nebula mist. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Cozy lo-fi dusk palette: deep indigo and dusty purple space, lavender and periwinkle nebula clouds, peach-pink glow behind Earth, warm golden accents, twinkling 4-point pixel sparkles, a shooting star. All objects have a thin dark indigo pixel outline and a soft top-left highlight. Calm, magical, rich in detail but very readable, kids game for ages 10-11, clear empty space between the islands.
```

**I-скетч. Карандашный набросок той же идеи** (сначала проверить композицию)
```
Rough concept sketch of a wide scrolling video game level map in space, isometric three-quarter view: six small floating rock islands drift from left to right, each with a big planet behind it: a launch base with a rocket and Earth with the Moon, a red Mars island with a rover and domes, a cluster of small asteroids, an icy island with a space station in front of striped Jupiter, an island on the rings of Saturn with a telescope, and a final crystal island with a portal, a crown and a spiral galaxy. A winding dotted path with rope bridges connects them, and on each island the path passes five small round level circles. A tiny astronaut cat with a flag stands by one of the first circles. Loose pencil and ink sketch on warm off-white paper, light lavender and soft golden watercolor wash in a few places, game design concept page, clean readable composition, lots of empty space.
```

**Negative prompt** (для всех):
```
realistic, photo, 3D render, smooth vector gradients, glossy plastic, blurry, noisy, harsh black outlines, neon, dark gritty, scary, cluttered, split screen, panels, frames, grid, user interface, buttons, text, letters, numbers, watermark, logo
```

---

## 5. Карта мира: острова → `Assets/Resources/Map/`
Главный экран — карта из парящих островов. Сейчас острова **нарисованы кодом**. Если положить картинку `island_<id>.png`, игра сама поставит её вместо нарисованного острова (вместе с постройкой).

Генерировать в **1024×1024**, на белом фоне, потом вырезать фон как раньше: `Design/tools/cutout.py`. Кот, туман и замки игра дорисует сама.

**Важно:** остров должен быть **круглым и «пухлым»**, как на концепте, а не кубиком. Если всё равно выходит кубик, используйте img2img: вырежьте нужный остров из концепт-арта, подайте его как картинку-основу и поставьте denoise **0.5–0.65**. Тогда форма и детали сохранятся, а качество станет выше.

**Negative prompt** (для островов):
```
cube, square block, flat tile, box shape, sharp straight edges, isometric cube, empty grass, realistic, photo, 3D render, smooth gradients, blurry, text, watermark
```

| Файл | Остров |
|---|---|
| `island_space.png` | Space |
| `island_earth.png` | Earth's Treasures |
| `island_tech.png` | Technology |
| `island_life.png` | Life and Water |
| `island_energy.png` | Energy and Light |

**`island_space`**
```
A charming small floating island for a cozy game world map, seen from slightly above at a three-quarter angle. The island has an organic rounded irregular shape like a soft blob, NOT a square or a cube: a thick bumpy lush grass top that bulges and hangs over the edges in soft lumps, and underneath a big chunky rounded cone of brown earth with layered soil, embedded grey stones, a tiny glowing window, little hanging roots and vines, and a couple of small rocks floating just below the tip. The grass top is full of tiny details: small bushes, flowers, mushrooms, pebbles, a short wooden fence, a little lantern and a winding dirt path. In the middle stands a big round observatory with a white-and-lavender dome, a large telescope poking out of a slit, round windows glowing warm yellow and a little door with steps; next to it a small cream-and-red rocket stands on a round launch pad, pointing up, with a tiny satellite dish and a signpost with a star. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the roots at the bottom, on a plain flat pure white background. No text, no letters, no sparkles, no stars, no sky, no clouds, no drop shadow, no glow on the background.
```

**`island_earth`**
```
A charming small floating island for a cozy game world map, seen from slightly above at a three-quarter angle. The island has an organic rounded irregular shape like a soft blob, NOT a square or a cube: a thick bumpy lush grass top that bulges and hangs over the edges in soft lumps, and underneath a big chunky rounded cone of brown earth with layered soil, embedded grey stones, a tiny glowing window, little hanging roots and vines, and a couple of small rocks floating just below the tip. The grass top is full of tiny details: small bushes, flowers, mushrooms, pebbles, a short wooden fence, a little lantern and a winding dirt path. In the middle a big cluster of glowing blue and cyan crystals grows around a dark cave entrance with wooden beams, a small mine cart full of gold nuggets sits on short rails in front, with a pickaxe, a few grey boulders and sparkling gems in the grass. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the roots at the bottom, on a plain flat pure white background. No text, no letters, no sparkles, no stars, no sky, no clouds, no drop shadow, no glow on the background.
```

**`island_tech`**
```
A charming small floating island for a cozy game world map, seen from slightly above at a three-quarter angle. The island has an organic rounded irregular shape like a soft blob, NOT a square or a cube: a thick bumpy lush grass top that bulges and hangs over the edges in soft lumps, and underneath a big chunky rounded cone of brown earth with layered soil, embedded grey stones, a tiny glowing window, little hanging roots and vines, and a couple of small rocks floating just below the tip. The grass top is full of tiny details: small bushes, flowers, mushrooms, pebbles, a short wooden fence, a little lantern and a winding dirt path. In the middle stands a cozy little workshop with salmon-red walls, a purple roof, a chimney with a puff of smoke, a big wooden door and warm windows, two big orange gears on the roof, and a short conveyor belt in front carrying a glass bottle, a metal can and a plastic cup, with a toolbox and crates nearby. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the roots at the bottom, on a plain flat pure white background. No text, no letters, no sparkles, no stars, no sky, no clouds, no drop shadow, no glow on the background.
```

**`island_life`**
```
A charming small floating island for a cozy game world map, seen from slightly above at a three-quarter angle. The island has an organic rounded irregular shape like a soft blob, NOT a square or a cube: a thick bumpy lush grass top that bulges and hangs over the edges in soft lumps, and underneath a big chunky rounded cone of brown earth with layered soil, embedded grey stones, a tiny glowing window, little hanging roots and vines, and a couple of small rocks floating just below the tip. The grass top is full of tiny details: small bushes, flowers, mushrooms, pebbles, a short wooden fence, a little lantern and a winding dirt path. In the middle stands a light-blue glass greenhouse with white frames and green plants and flowers inside, a small blue water tower next to it, a tiny vegetable garden with carrots and a watering can, and a small pond. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the roots at the bottom, on a plain flat pure white background. No text, no letters, no sparkles, no stars, no sky, no clouds, no drop shadow, no glow on the background.
```

**`island_energy`**
```
A charming small floating island for a cozy game world map, seen from slightly above at a three-quarter angle. The island has an organic rounded irregular shape like a soft blob, NOT a square or a cube: a thick bumpy lush grass top that bulges and hangs over the edges in soft lumps, and underneath a big chunky rounded cone of brown earth with layered soil, embedded grey stones, a tiny glowing window, little hanging roots and vines, and a couple of small rocks floating just below the tip. The grass top is full of tiny details: small bushes, flowers, mushrooms, pebbles, a short wooden fence, a little lantern and a winding dirt path. In the middle stands a white windmill with a red cap and four cream sails, next to it a small blue solar panel on a stand and a tiny striped red-and-white lighthouse with a warm light at the edge of the island. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the roots at the bottom, on a plain flat pure white background. No text, no letters, no sparkles, no stars, no sky, no clouds, no drop shadow, no glow on the background.
```

**`BackgroundMap`** → `Assets/Resources/Backgrounds/BackgroundMap.png` (1920×1080, фон карты; без него используется обычный фон)
```
A calm empty dusk sky background for a game world map, wide 16:9. Deep indigo sky at the top with a pixel spiral galaxy, a few twinkling 4-point sparkles and a shooting star, turning into dusty purple and a soft peach-pink glow near the horizon. Soft lavender and periwinkle pixel clouds drifting low along the bottom and the sides, like a sea of clouds. Lots of empty space in the middle for floating islands. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. No ground, no buildings, no islands, no characters, no text.
```

---

## 6. Карта «Космос»: острова → `Assets/Resources/Map/`
Карта уже работает с островами, нарисованными кодом. Сгенерированный `space_<id>.png` игра подставит сама. Планеты за островами, астероиды, кот и кнопки уровней рисует игра.

Генерировать **1024×1024** на белом фоне, вырезать `Design/tools/cutout.py`. **Главное: передняя половина острова пустая**, там стоят кнопки уровней.

Negative — тот же, что для островов карты мира (раздел 5).

| Файл | Остановка |
|---|---|
| `space_earth.png` | Земля и Луна |
| `space_mars.png` | Марс |
| `space_jupiter.png` | Юпитер |
| `space_saturn.png` | Сатурн |
| `space_galaxy.png` | Галактика (финал) |

**`space_earth`**
```
A charming small floating island for a cozy space adventure map, seen from slightly above at a three-quarter angle. Organic rounded irregular shape like a soft blob, NOT a square or a cube, with a chunky rounded cone of rock underneath, small hanging roots or crystals and a couple of tiny pebbles floating below the tip. IMPORTANT: the front half of the top surface is flat, open and empty (the game puts three round level buttons there); all buildings and details stand on the back half. The top is lush green grass. On the back half: a cozy domed observatory with a telescope and warm windows, and a small cream-and-red rocket on a round launch pad pointing up, a little satellite dish and a few bushes. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the bottom tip, on a plain flat pure white background. No text, no letters, no numbers, no sparkles, no stars, no planets, no sky, no drop shadow, no glow on the background.
```

**`space_mars`**
```
A charming small floating island for a cozy space adventure map, seen from slightly above at a three-quarter angle. Organic rounded irregular shape like a soft blob, NOT a square or a cube, with a chunky rounded cone of rock underneath, small hanging roots or crystals and a couple of tiny pebbles floating below the tip. IMPORTANT: the front half of the top surface is flat, open and empty (the game puts three round level buttons there); all buildings and details stand on the back half. The top is rusty red Martian sand with small rocks and craters, the rock underneath is red-brown. On the back half: two small glass dome habitats with warm lights, a tiny six-wheeled rover and a little flag. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the bottom tip, on a plain flat pure white background. No text, no letters, no numbers, no sparkles, no stars, no planets, no sky, no drop shadow, no glow on the background.
```

**`space_jupiter`**
```
A charming small floating island for a cozy space adventure map, seen from slightly above at a three-quarter angle. Organic rounded irregular shape like a soft blob, NOT a square or a cube, with a chunky rounded cone of rock underneath, small hanging roots or crystals and a couple of tiny pebbles floating below the tip. IMPORTANT: the front half of the top surface is flat, open and empty (the game puts three round level buttons there); all buildings and details stand on the back half. The top is pale blue ice and snow with small cracks, the rock underneath is icy blue-grey with icicles. On the back half: a small round space station module with solar panels and a satellite dish, and a few ice crystals. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the bottom tip, on a plain flat pure white background. No text, no letters, no numbers, no sparkles, no stars, no planets, no sky, no drop shadow, no glow on the background.
```

**`space_saturn`**
```
A charming small floating island for a cozy space adventure map, seen from slightly above at a three-quarter angle. Organic rounded irregular shape like a soft blob, NOT a square or a cube, with a chunky rounded cone of rock underneath, small hanging roots or crystals and a couple of tiny pebbles floating below the tip. IMPORTANT: the front half of the top surface is flat, open and empty (the game puts three round level buttons there); all buildings and details stand on the back half. The top is sandy golden dust with small pale rocks, the rock underneath is warm beige. On the back half: a big brass telescope on a tripod pointing up, a small dome hut and a few round boulders. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the bottom tip, on a plain flat pure white background. No text, no letters, no numbers, no sparkles, no stars, no planets, no sky, no drop shadow, no glow on the background.
```

**`space_galaxy`**
```
A charming small floating island for a cozy space adventure map, seen from slightly above at a three-quarter angle. Organic rounded irregular shape like a soft blob, NOT a square or a cube, with a chunky rounded cone of rock underneath, small hanging roots or crystals and a couple of tiny pebbles floating below the tip. IMPORTANT: the front half of the top surface is flat, open and empty (the game puts three round level buttons there); all buildings and details stand on the back half. The top is soft lavender crystal ground, the rock underneath is deep purple with glowing crystals. On the back half: a cluster of tall glowing purple and pink crystals around a round magic portal with a swirling galaxy inside, and a small golden crown on a pedestal. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. Lit from the top-left with a soft highlight, shadows on the lower right. A one-pixel dark indigo outline around everything. Warm, slightly muted colors of a cozy dusk-themed kids game. A single floating island centered in the frame, filling about two thirds of the image, fully visible including the bottom tip, on a plain flat pure white background. No text, no letters, no numbers, no sparkles, no stars, no planets, no sky, no drop shadow, no glow on the background.
```

**`BackgroundSpaceMap`** → `Assets/Resources/Backgrounds/BackgroundSpaceMap.png` (1920×1080; без него карта берёт фон карты мира)
```
A calm empty deep space background for a game level map, wide 16:9. Deep indigo and dusty purple space with soft lavender and pink nebula clouds, a faint spiral galaxy far away, scattered tiny pixel stars and a few twinkling 4-point sparkles, slightly lighter and warmer near the bottom. Lots of calm empty space for floating islands and buttons. Retro 16-bit pixel art in the style of a SNES game, every pixel is a large crisp square block, gentle checkerboard dithering, no anti-aliasing. No planets, no islands, no ground, no buildings, no characters, no text.
```

---

## Порядок работы (советую)
1. Сначала сгенерируй 3–4 картинки, например `Earth`, `Mars`, `basalt`, `salt`, и положи их в папки.
2. Я проверю, как они выглядят в игре, и при необходимости подправлю размеры.
3. Если всё хорошо, генерируй остальное пачкой.

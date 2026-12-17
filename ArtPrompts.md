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

Промпты (по одному на строку):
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

Промпт строится так же, как для остальных предметов: описание предмета + хвост стиля из [Design/StyleGuide.md](Design/StyleGuide.md).

---

## Порядок работы (советую)
1. Сначала сгенерируй 3–4 картинки, например `Earth`, `Mars`, `basalt`, `salt`, и положи их в папки.
2. Я проверю, как они выглядят в игре, и при необходимости подправлю размеры.
3. Если всё хорошо, генерируй остальное пачкой.

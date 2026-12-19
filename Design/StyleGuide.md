# Axiom Playground: стайл-гайд «Cozy Dusk Pixel»

Референсы лежат в [reference/](reference/): главный экран, Space Quiz, Planet Order, Find the Planet и меню Solar System.
Для генераторов картинок лучший референс — `01-home.jpg`: на нём есть все элементы стиля.

---

## 1. Мастер-промпт для генераторов картинок
Для Leonardo, Midjourney, ComfyUI, DALL·E, Ideogram и других.
Вставляй этот блок **в конец** любого промпта. В начале промпта описывай только *что* на экране, а этот блок отвечает за *как*.

```
cozy lo-fi pixel art, 16-bit indie game style, chunky crisp pixels with gentle dithering, dreamy dusk atmosphere, soft pastel palette of deep indigo night sky, lavender and periwinkle clouds, peach-pink glow near the horizon and warm golden accents, twinkling 4-point pixel sparkles, a pixel spiral galaxy and a shooting star in the sky, all objects with a thin dark indigo pixel outline and a soft top-left highlight, UI made of rounded pixel panels in cream and pastel colors with a dark indigo pixel border and a slightly darker bottom edge, chunky rounded pixel font in cream with a dark indigo outline, calm, sweet, magical, very readable, kids game for ages 10-11
```

**Короткая версия**, для моделей с лимитом длины промпта:
```
cozy lo-fi pixel art, dreamy dusk, deep indigo sky, lavender clouds, peach horizon glow, golden sparkles, dark indigo pixel outlines, cream rounded pixel UI panels, chunky rounded pixel font, calm sweet kids game
```

**Negative prompt:**
```
realistic, photo, 3D render, smooth vector gradients, glossy plastic, blurry, noisy, harsh black outlines, neon, dark gritty, scary, cluttered, gibberish text, misspelled words, watermark, logo
```

**Для экранов с пейзажем внизу** (главный экран, меню, викторина), допиши:
```
foreground at the bottom: pixel hills and pine trees by a calm lake reflecting the sky, a small domed observatory with warm glowing windows, a glowing lantern, a cute small kid or astronaut cat sitting with its back to the viewer, looking at the sky
```

**Для отдельных предметов** (иконки, планеты, камни), вместо пейзажа:
```
single game item icon, centered, plain flat white background, no text, no scenery
```

---

## 2. Описание стиля для LLM
Для ChatGPT, Claude, Gemini: чтобы модель писала промпты или код в этом стиле. Вставляй целиком.

```
Visual style of the game "Axiom Playground" (educational game for kids 10-11, 5th grade): "Cozy Dusk Pixel".

Overall mood: calm, sweet, magical, cozy. Like a quiet evening looking at the stars. Never loud, never neon, never scary.

Rendering: lo-fi 16-bit pixel art with chunky crisp pixels and gentle dithering in gradients. No smooth vector gradients, no 3D, no glossy plastic.

Palette (approximate):
- Sky / background: deep indigo #2B2D5C to dusty purple #4A3F7A
- Clouds: lavender #B9A6E0, periwinkle #8F8CD6, pink #E9A6C4
- Horizon glow: peach #F4B69A
- Accents and sparkles: warm gold #F6D27A, sun yellow #FFD15C, orange #F29A4A
- UI panels: cream #F6EEDC, light lavender #DCD5F0
- Outlines and dark text: dark indigo #2A2550 (never pure black)
- Button fills: peach #F4A27E, mint #9EDFA8, lavender #C7A6F0, sky blue #4E6FD0, honey #F2C45E, plum #6E4A7E

Typography: chunky rounded pixel font. Titles cream with a thick dark indigo outline and a 1-2 px drop shadow. Body text dark indigo on cream panels.

UI components:
- Panels and cards: rounded pixel rectangles, cream or light lavender fill, 2-3 px dark indigo border, slightly darker bottom edge (a pixel "bevel") so they look pressable.
- Buttons: pastel fill (peach, mint, lavender), small pixel icon on the left, bold title plus a smaller subtitle.
- Small chips (Back, counter "1/8"): light lavender rounded pixel pill with dark indigo text.
- Highlights: soft golden glow and 4-point pixel sparkles; correct answers get mint glow plus tiny pixel stars and hearts.
- Empty slots: dashed circle outlines.

Recurring world details: pixel spiral galaxy, shooting star, crescent moon, 4-point sparkles, soft clouds; at the bottom a dusk landscape with hills, pine trees, a lake with reflections, a small domed observatory with warm windows, a lantern, and a kid or astronaut cat seen from behind.

Characters and objects: cute but not babyish. The Sun has a sleepy kawaii face; planets usually have no faces. All objects have a thin dark indigo outline and a top-left highlight.
```

---

## 3. Палитра (примерные hex)
| Роль | Цвет | Hex |
|---|---|---|
| Небо (фон) | тёмный индиго | `#2B2D5C` |
| Небо, светлее | пыльный фиолетовый | `#4A3F7A` |
| Облака | лаванда / барвинок / розовый | `#B9A6E0` / `#8F8CD6` / `#E9A6C4` |
| Свечение у горизонта | персик | `#F4B69A` |
| Акценты, искры | тёплое золото | `#F6D27A` |
| Панели | крем / светлая лаванда | `#F6EEDC` / `#DCD5F0` |
| Контур и тёмный текст | тёмный индиго | `#2A2550` |
| Кнопки | персик / мята / лаванда | `#F4A27E` / `#9EDFA8` / `#C7A6F0` |
| Карточки игр | синий / мёд / слива | `#4E6FD0` / `#F2C45E` / `#6E4A7E` |

Цвета я снимал на глаз с картинок, поэтому они приблизительные. Когда начну переделывать игру, подгоню их точно по референсам.

---

## 4. Правила (да / нет)
**Да:**
- тёмно-индиговый контур вместо чёрного;
- мягкие пастельные цвета и тёплые золотые акценты;
- спокойные сумерки, звёзды и облака;
- у каждой панели и кнопки тёмная нижняя кромка;
- текст всегда крупный и читаемый.

**Нет:**
- чистый чёрный цвет, неон, кислотные цвета;
- гладкие градиенты и 3D-рендер;
- мелкий текст, перегруженные экраны;
- страшные или агрессивные образы.

---

## 5. Как держать стиль стабильным в разных моделях
- **Leonardo:** загружай `01-home.jpg` как **Style Reference**, сила примерно 0.5–0.7.
- **Midjourney:** используй `--sref` с этой картинкой и закрепи `--seed`, если попался удачный.
- **ComfyUI:** IP-Adapter со стилем по референсу. Потом можно обучить свою LoRA примерно на 15–20 удачных картинках.
- **ChatGPT / DALL·E и Gemini:** прикладывай 1–2 референса и пиши *"match the exact style of the attached image"*.
- Одна генерация = один экран или один предмет. Текст на моках ИИ часто путает, это нормально: в игре текст настоящий.

# Artwork / Графика

**EN.** The checked-in assets are sufficient for a build. To generate the token mesh and its editable GLB from the procedural source, run Node.js from the project root.

**RU.** Для сборки достаточно файлов из репозитория. Чтобы заново сгенерировать сетку токена и редактируемый GLB, запусти Node.js из корня проекта.

    node artwork/build-model.cjs assets/model.bin "artwork/Fortnite Token.glb"

**EN.** The hand silhouettes ship as **assets/hands.bin**. It stores a little-endian 32-bit width, height, and point count, followed by each point's 16-bit x, 16-bit y, and 8-bit brightness. The optional extractor takes a compatible 3840 × 2160 RGB reference image and requires Python, Pillow, and NumPy.

**RU.** Силуэты рук лежат в **assets/hands.bin**. Сначала записаны ширина, высота и число точек по 32 бита в порядке little-endian. Далее для каждой точки идут x и y по 16 бит и яркость в 8 бит. Вспомогательному скрипту нужна совместимая RGB-картинка 3840 × 2160, а также Python, Pillow и NumPy.

    python artwork/extract_hands.py reference.png assets/hands.bin


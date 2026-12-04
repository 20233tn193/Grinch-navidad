# Prompts para crear los personajes con IA

Flujo recomendado:
1. **Gemini (imagen)** → genera la hoja del personaje (frente, lado y espalda) con fondo blanco.
2. **Meshy / Tripo / TRELLIS (imagen a 3D)** → sube la vista de frente y genera el modelo `.glb` o `.fbx`.
3. **Mixamo (opcional)** → sube el `.fbx` para ponerle esqueleto y animaciones (caminar, agacharse, idle).
4. **Unity** → arrastra el `.fbx` a `Assets/_Game/Models/` y reemplaza el modelo de primitivas.

Reglas para que el 3D salga bien:
- Pose en "A" (brazos un poco separados del cuerpo), de cuerpo completo, sin cortar los pies.
- Fondo blanco liso, luz pareja, sin sombras fuertes ni efectos.
- Un solo personaje por imagen, sin texto ni marcas de agua.
- Pide estilo "3D cartoon / stylized" para que se vea bien con el resto del juego.

---

## 1. Gruñón (protagonista)

```
Character design sheet of an original stylized 3D cartoon creature named "Gruñón": a short, round, grumpy furry hermit who lives in a snowy mountain cave. Chubby pear-shaped body about 1.6 m tall, shaggy moss-green fur with lighter olive belly, big fluffy tufts on the head, elbows and shoulders. Round head with heavy droopy eyelids, bushy dark-green eyebrows, small dark button nose on a wide muzzle, a permanent grumpy frown. Small rounded ears with pink inside. Short arms with three thick fingers, big flat feet with three toes. Wears a long hand-knitted purple scarf with a brown patch and frayed ends, and carries a large burlap sack tied with rope on his back. Personality: cranky but secretly lonely. Front view, side view and back view, A-pose, full body, plain white background, soft even studio lighting, Pixar-like stylized 3D render, no text.
```

Variante sin saco (para el modelo base que se anima):
```
Same character "Gruñón" without the sack, A-pose, front view only, full body, plain white background, even lighting, stylized 3D cartoon render, no text.
```

## 2. Lulú (la niña de la última casa)

```
Character design sheet of an original stylized 3D cartoon girl named "Lulú", 7 years old, about 1.1 m tall. Warm curious expression, big brown eyes, rosy cheeks, freckles, two thick chestnut-brown braids. Wears a purple winter coat with big round wooden buttons, a pink knitted scarf, a pink knitted beanie with a white pom-pom, white mittens on a string, striped wool tights and brown snow boots. Holding nothing. Front view, side view and back view, A-pose, full body, plain white background, soft even studio lighting, Pixar-like stylized 3D render, no text.
```

## 3. Vecinos de Villa Copito (en pijama)

Vecino sonámbulo:
```
Character design sheet of an original stylized 3D cartoon villager, a chubby middle-aged man sleepwalking: eyes half-closed, sleepy smile, round red nose, big curly mustache. Wears blue-and-white striped flannel pajamas, a long floppy blue nightcap with a white pom-pom, and fuzzy slippers. Arms stretched forward like a sleepwalker. Front view, side view and back view, full body, plain white background, even studio lighting, stylized 3D cartoon render, no text.
```

Vecina dormida:
```
Character design sheet of an original stylized 3D cartoon villager, an elderly woman in a long green nightgown with small snowflake prints, a knitted shawl, curly grey hair in a bun with curlers, round glasses on the forehead, a long green nightcap with a pom-pom, and wool slippers. Calm sleepy expression. Front view, side view and back view, A-pose, full body, plain white background, even lighting, stylized 3D cartoon render, no text.
```

## 4. Utilería (opcional)

Casa:
```
Stylized 3D cartoon winter cottage for a cozy Christmas village game: one floor, pastel blue wooden siding, steep red shingle roof covered with thick snow, stone chimney with smoke, round wooden front door with a Christmas wreath, two warm glowing windows with wooden shutters, colorful string lights along the roof edge, small snowy porch with a lantern. Three-quarter view, plain white background, even lighting, no text.
```

Árbol de Navidad:
```
Stylized 3D cartoon Christmas tree, slightly crooked and chubby, dense dark green branches with snow on the tips, red, gold and blue round ornaments, warm string lights, a big golden star on top, wooden stand wrapped in red cloth. Plain white background, even lighting, no text.
```

Regalos:
```
Set of six stylized 3D cartoon Christmas gift boxes of different sizes and shapes (cube, tall box, round hat box, flat box), wrapped in red, green, blue and gold paper with patterns (stripes, dots, snowflakes), big satin bows. Plain white background, even lighting, no text.
```

---

Cuando tengas los `.fbx` / `.glb`, ponlos en `Assets/_Game/Models/` y anota en este repo de dónde salió cada uno (herramienta y licencia).

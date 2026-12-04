# CRIMSON RUSH · Niveles 1 (TICs), 2 (DN), 3 (Química) y 4 (Rectoría) — Unity 2D

## Cómo jugarlo
1. En Unity: menú **Crimson Rush › Construir TODO (Niveles 1 a 4)**
   (o **Construir sólo Nivel 1 / 2 / 3 / 4**). Configura los sprites, crea animaciones + Animator Controllers,
   tiles y las escenas `Nivel1_TICs`, `Nivel2_DN`, `Nivel3_Quimica` y `Nivel4_Rectoria` (en ese orden en Build Settings).
2. Abre `Nivel1_TICs` y pulsa **Play**. Al vencer a cada jefe, **ENTER** carga el siguiente nivel.
   Para probar un nivel directamente, abre su escena en `Scenes/` y pulsa Play.

Vuelve a ejecutar el menú cada vez que edites un archivo de `Levels/`.

## Nivel 4 · Rectoría (dificultad alta · NIVEL FINAL) — 352 × 52 tiles
Rascacielos ostentoso en vino y oro: escalinata de alfombra roja, columnas y estatuas de oro, candelabros, libreros,
globos y sacos de dinero. Es el **nivel más vertical**: el archivo `Levels/Nivel4_Rectoria.txt` usa bloques de
**52 filas** (los niveles 1-3 usan 12) y la cámara sigue a Crimson también hacia arriba.
**Objetivo:** subir a la cima, vencer a **la Rectora Vipera** y **escapar antes de que la torre se derrumbe**.

| Zona | Qué enseña |
|---|---|
| 1 · Vestíbulo y escalinata | Escalinata y balcón con **torreta dorada**, credencial, mármol dorado, **candelabros** que caen, guardia, hueco con tirolesa, **dron de prensa** |
| 2 · La torre | Subida vertical por repisas y plataforma elevadora, torreta, drones, jaula y cuarto secreto con la Constancia |
| 3 · Biblioteca y despacho | Guardias + drones + torretas a la vez, jaula sobre los libreros, puerta con lector, mármol |
| Arena | Salón de la Rectora → la torre (fase 2) → la azotea (fase 3) → tirolesa de escape |

- **Torreta dorada** (`GoldTurret`): apunta, brilla y dispara **ráfagas de 3 monedas** a la altura del pecho. Salta,
  deslízate por debajo (S) o desvíalas con J / L. 3 golpes la destruyen (la Embestida cuenta doble).
- **Dron de prensa** (`PressDrone`): flota cerca, enfoca la lente y su **flash nubla la pantalla 1 s** (el Modo Rush lo ignora).
  Si te toca, daña. Muere de un golpe.
- **Candelabro** (`FallingSheet` con otro sprite): cae cuando pasas debajo; su sombra avisa dónde.
- **La Rectora Vipera** (`ViperaBoss`, 30 de vida, 3 fases):
  - Ataques: **sacos de dinero** (caen y revientan en monedas a los 2-3 s), **lluvia de monedas** (destellos en el techo
    avisan dónde caen; siempre queda un hueco libre) y **mordida venenosa** (se lanza hacia ti y escupe veneno que deja charcos 4 s).
  - **Punto débil:** un *escudo de becas* bloquea patadas, plumas y Embestidas. Sólo sus **sacos devueltos con la EMBESTIDA**
    (Shift / K) la dañan (3) y la dejan **MAREADA** unos segundos: ahí sí le entran patadas y plumas.
  - **Fase 1 · Salón** (30 → 20): pelea en su salón.
  - **Fase 2 · Escapa por la torre** (20 → 10): rompe el techo y sube por la torre de repisa en repisa; persíguela hacia
    arriba mientras te lanza sacos, veneno y **drones de prensa**. Arriba se defiende en la azotea.
  - **Fase 3 · Carrera final** (10 → 0): derrumba la torre y huye por la azotea. **El derrumbe te persigue** (si te
    alcanza, caes). Al vencerla se abre la barrera: **corre a la tirolesa** y escapa hasta la salida.
  - Si caes en la fase 2 o 3 vuelves al inicio de **esa** fase (no de toda la pelea). En la arena las plumas reaparecen.
- **Final:** la pantalla de resultados muestra el final del juego; si rescataste a los 3 compañeros del nivel,
  también el **final extra**. ENTER vuelve a empezar desde el Nivel 1.

### Leyenda nueva (Nivel 4)
`t` torreta dorada · `d` dron de prensa · `r` Vipera · `1` trampilla del salón hacia la torre · `*` repisas de Vipera (fase 2)
· `2` Vipera en la cima · `3` final de la azotea · `4` inicio del derrumbe · `5` barrera (se abre al vencerla)
· `6` salida (fin del juego) · `7` / `8` puntos de control de las fases 2 y 3.

## Nivel 3 · Edificio de Química (dificultad media-alta) — 250 tiles
Laboratorios en ruinas (ácido y morado): pizarrones con fórmulas, tubos que gotean ácido, charcos corrosivos y gas tóxico.
**Objetivo:** detener la fuga de gas cerrando las **3 válvulas** (golpéalas) — la compuerta de seguridad no se abre sin ellas —
y vencer a **Warningbug, el Escarabajo Bombardero**. Al vencerla obtienes la credencial de Rectoría.

| Zona | Qué enseña |
|---|---|
| 1 · Laboratorio | Charcos de ácido, tubos que gotean, matraces explosivos, pasillo de gas morado + válvula, credencial |
| 2 · Tubería de gas | **Gas verde: gravedad invertida** — corres por el techo para cruzar un foso enorme (salta "hacia abajo" para esquivar los bultos del techo) |
| 3 · Almacén de reactivos | Elevador, cuarto secreto con la Constancia, puerta con lector, última válvula y compuerta |
| Arena | Laboratorio principal con plataformas |

- **Gas morado** (`GasZone`, Slow): te frena mientras estás dentro; la válvula de su zona lo disipa para siempre.
- **Gas verde** (`GasZone`, Invert): invierte la gravedad mientras estás dentro (Crimson se da la vuelta y camina por el techo).
- **Charco de ácido** (`AcidPuddle`) y **tubo que gotea** (`AcidDrip`): dañan y frenan.
- **Matraz explosivo** (`ExplosiveFlask`): te ve, se enciende, corre hacia ti y estalla. Rómpelo de lejos con la Pluma.
- **Válvula** (`Valve`): objetivo del nivel; un golpe la cierra.
- **Warningbug** (`WarningbugBoss`): Fase 1 dispara ácido hirviente (tiro parabólico) desde el suelo; Fase 2 (≤50%) vuela y
  lanza bombas de humo que dejan nubes moradas. **Punto débil:** tras 3 disparos (o 3 tandas de bombas) se **sobrecalienta**
  y durante ~2,6 s recibe **daño doble**. Sus proyectiles se pueden desviar con J o L.

## Controles
| Acción | Teclado | Mando |
|---|---|---|
| Correr | A/D o ←/→ | Stick / cruceta |
| Saltar / doble salto (soltar = salto corto) | Espacio, W, ↑ | A / Cruz |
| Deslizarse (corriendo) | S, ↓ | B / Círculo |
| Embestida Carmesí (1 barra) | Shift izq., K | RB / RT |
| Patada (cuerpo a cuerpo, gratis) | J | X / Cuadrado |
| Pluma Filo (a distancia, gratis) | L o U | Y / Triángulo |
| Interactuar (montar / bajar de la silla ejecutiva) | E | LB |
| Siguiente nivel (en la pantalla de resultados) | Enter | Start |
| Reiniciar nivel | Ctrl+R (o R al terminar) | — |
| Silenciar / activar música | M | — |

## Nivel 2 · Edificio de DN (dificultad media) — 240 tiles
Oficinas de lujo con ventanales a los cerros y torres de luz, mármol y dorado.
**Objetivo:** destruir las **4 pilas de contratos** de venta del campus (la compuerta del archivo no se abre sin ellas)
y vencer a **Haena, la Hiena Ejecutiva**.

| Zona | Qué enseña |
|---|---|
| 1 · Recepción | Mármol resbaladizo, primera pila de contratos, **silla ejecutiva** (E) para embestir guardias |
| 2 · Oficinas | Sellos voladores, maletines trampa, trituradoras, **plataforma elevadora**, credencial y puerta |
| 3 · Archivo | Guardias, elevador, cuarto secreto con la Constancia, compuerta de contratos |
| Arena | Haena en su escritorio sobre una tarima; el suelo de la arena es mármol |

- **Mármol** (`SlipperySurface`): aceleras lento y frenas/giras muy tarde.
- **Silla ejecutiva** (`ExecutiveChair`): a toda velocidad sobre el mármol, embiste (daño de Embestida) guardias,
  sellos, maletines y contratos; fuera del mármol se frena; chocar contra una pared te tira.
- **Sello volador** (`FlyingStamp`): te sigue y cae en picada; si te aplasta te deja **quieto 1 s**. Muere de un golpe.
- **Guardia** (`Guard`): patrulla y embiste con el tolete; 3 golpes, o 1 Embestida / silla.
- **Maletín trampa** (`BriefcaseTrap`): muerde si pasas a su lado (daño + te frena). Se rompe de un golpe.
- **Trituradora** (`Shredder`): daña y frena al tocarla.
- **Plataforma elevadora** (`Elevator`): sube y baja entre pisos.
- **Haena** (`HaenaBoss`): Fase 1 desde su escritorio lanza **carpetas-shuriken** (puedes desviarlas con J o L);
  Fase 2 (≤50%) baja al mármol con la **corbata-látigo**. Su **risa sónica** frena y empuja (el Rush la ignora).
  **Punto débil:** sólo recibe daño **mientras se ríe**. En la arena hay plumas que reaparecen.

Al terminar cada nivel se muestra un **rango C–S** (compañeros rescatados, Constancia, tiempo y caídas).

## Audio
Todo el audio es original y está sintetizado por código (`Assets/CrimsonRush/Audio`):
- **Música:** nivel 1 (synthwave, 124 bpm), jefe Kenji (150 bpm), nivel 2 (funk de oficina, 112 bpm),
  jefa Haena (144 bpm), nivel 4 (barroco oscuro con órgano y clavecín, 118 bpm), jefa Vipera (150 bpm),
  carrera final contra Vipera (172 bpm, con campanas de alarma) y fanfarria de victoria.
- **Efectos:** 52 en total.

`AudioManager` cambia a la música del jefe al entrar en la arena y vuelve a la del nivel si mueres.

## Nivel 1 · Zonas (458 tiles)
0 Inicio · 1 Deslizamiento y embestida · 2 Virus y tirolesa · A Salones cerrados · 3 Ondas Wi-Fi, chispas y láminas ·
B Sala de servidores (tirolesas encadenadas) · 4 Servidores, puerta y Constancia · C Pasillo final · 5 Arena de Kenji

## Sistemas comunes
- **Medidor Carmesí** (`CrimsonMeter`): 3 barras. +1 barra cada 3 s corriendo a toda velocidad sin parar
  (la tirolesa y la silla cuentan) o por Pluma Carmesí. Cada golpe o choque frontal a toda velocidad resta 1 barra.
- **Modo Rush**: automático con 3 barras, 6 s, daño x2, inmune a frenado/empujones/aturdimiento, Embestida gratis.
- **Salud**: 3 corazones, el Café cura 1, checkpoints a mitad de cada zona; caer a un hueco quita 1 corazón.
- **Jugador** (`PlayerController`): máquina de estados Idle/Run/Jump/DoubleJump/Fall/Slide/Dash/Hurt/Zipline/Chair
  sobre `Rigidbody2D` + `CapsuleCollider2D`; el estado reproduce el clip del mismo nombre en el `Animator`.
- **Jefes** (`IBoss`): la `BossArena` cierra la compuerta, fija la cámara y arranca al jefe; si mueres se reinicia.
- **Escenario**: Tilemaps (`Solidos`, `Plataformas` con PlatformEffector2D y `Marmol`), parallax de 3 capas propio
  de cada edificio, decoración automática, cámara con anticipación y temblor.

## Estructura
```
Art/        sprites recortados (Characters, Props, Props/DN, Tiles, Tiles/DN, UI)
Audio/      Music y SFX (.wav generados)
Editor/     CrimsonBuilder.cs (menú y constructor de niveles; cada nivel es un LevelDef)
Levels/     Nivel1_TICs.txt … Nivel4_Rectoria.txt (diseño en texto; la leyenda está en cada archivo)
Scripts/    Core · Player · Enemies · Hazards · Level · UI
Generated/  animaciones, controllers, tiles y materiales (se regeneran con el menú)
Scenes/     escenas generadas
```

## Ajustes rápidos
Todos los valores están expuestos en el Inspector: velocidades/saltos y mármol en **Crimson › PlayerController**,
segundos por barra y duración del Rush en **CrimsonMeter**, vida y tiempos de **KenjiBoss** / **HaenaBoss**,
velocidad de la **ExecutiveChair**, recorrido del **Elevator**, ciclos de cada **WifiWave**.

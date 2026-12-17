# ✈️ Control de Aeropuerto

![Control de Aeropuerto](docs/portada.png)

**Control de Aeropuerto** es un simulador en 3D del control de seguridad de un aeropuerto internacional, hecho en **Unity 6 (URP)**.
Eres el agente de la ventanilla: revisas los papeles de cada pasajero, pasas su equipaje por el escáner de rayos X y decides quién vuela... mientras intentas que tu familia llegue a fin de mes.

### 🎮 [Jugar en el navegador (itch.io)](https://aimar-heras.itch.io/control-de-aeropuerto)

> Proyecto de **DAM 2** (Desarrollo de Aplicaciones Multiplataforma) · Autor: **Aimar** ([@Aimarhv](https://github.com/Aimarhv))

| | |
|---|---|
| **Género** | Simulación / papeleo con decisiones |
| **Plataforma** | Windows 10/11 (64 bits) y navegador (WebGL) |
| **Motor** | Unity 6000.6.0f1 · Universal Render Pipeline · UI Toolkit · Input System |
| **Idiomas** | Español, euskera, inglés y árabe |
| **Duración** | 5 días (≈ 45–60 min) + modo infinito |
| **Versión** | 1.1.0 |

---

## Índice

- [Descargar y jugar](#-descargar-y-jugar)
- [Características](#-características)
- [Capturas](#-capturas)
- [Cómo se juega](#️-cómo-se-juega)
- [Controles](#️-controles)
- [Las normas de cada día](#-las-normas-de-cada-día)
- [El escáner de rayos X](#-el-escáner-de-rayos-x)
- [Dinero, familia y sobornos](#-dinero-familia-y-sobornos)
- [Sucesos imprevistos](#-sucesos-imprevistos)
- [Finales](#-finales)
- [Logros](#-logros)
- [Opciones y guardado](#️-opciones-y-guardado)
- [Abrir el proyecto en Unity](#️-abrir-el-proyecto-en-unity)
- [Cómo está hecho](#-cómo-está-hecho)
- [Estructura del proyecto](#-estructura-del-proyecto)
- [Créditos](#-créditos)
- [Licencia](#-licencia)

---

## 🎮 Descargar y jugar

- **En el navegador:** juega directamente en **[itch.io](https://aimar-heras.itch.io/control-de-aeropuerto)**, sin descargar nada.
- **Para Windows:**

1. Descárgalo desde **[itch.io](https://aimar-heras.itch.io/control-de-aeropuerto)** o desde **[Releases](../../releases)**: `Control de Aeropuerto (Windows).zip`.
2. Descomprímelo y abre **`Control de Aeropuerto.exe`**.
3. Si Windows muestra *"Windows protegió su PC"*, pulsa **Más información → Ejecutar de todas formas** (pasa con los juegos indie sin firma digital).

**Requisitos**

| | Mínimo | Recomendado |
|---|---|---|
| Sistema | Windows 10 64 bits | Windows 11 64 bits |
| Procesador | Intel Core i3 / Ryzen 3 | Intel Core i5 / Ryzen 5 |
| Memoria | 4 GB RAM | 8 GB RAM |
| Gráficos | Intel UHD 620 (gráficos en BAJOS) | GTX 1050 / RX 560 |
| Espacio | 300 MB | 300 MB |

---

## ✨ Características

- **5 días** con normas nuevas cada día: vuelos, impostores, visados, fugitivos y contrabando. Al terminar, **modo infinito** con todas las normas a la vez.
- **Turnos de día y de noche**, con reloj: si se acaba el turno, los que quedan en la cola se quedan sin atender.
- **Modo inspeccionar**: toca un dato del DNI o de la tarjeta y se compara solo (verde si está bien, rojo si no).
- **Interrogatorios**: pregunta el motivo del viaje o la fecha de nacimiento; los impostores suelen fallar.
- **Escáner de rayos X** generado por código, con filtros de color, metal, orgánico y blanco y negro, y objetos que despistan.
- **Sobornos**, una familia que depende de tu sueldo y **6 finales** distintos.
- **Sucesos imprevistos**: vuelos cancelados a última hora e inspecciones sorpresa del supervisor.
- **Rachas** de aciertos con premio, **15 logros**, **guardado automático** y menú de **opciones**.
- **Tutorial guiado** en dos partes (ventanilla y escáner), con práctica real y pistas.
- **Terminal viva**: pasajeros con su propia forma de andar que **cogen su maleta con la mano**, te miran cuando llegan a la ventanilla, gente sentada esperando, paseantes, megafonía con avisos, aviones en la pista y salida a la calle.
- **Interfaz con forma de móvil** para el menú de pausa, la carta de cada día y el resumen.
- **4 idiomas** con todo traducido, también los carteles 3D de la terminal; el árabe se escribe de derecha a izquierda.
- **Sonido realista**: ambiente de terminal, papeles, sello, bandejas, pasos, toses y teclado grabados; música y pitidos generados por código.

## 📸 Capturas

| | |
|---|---|
| ![Menú principal](docs/capturas/01_menu.jpg) | ![Carta del día en el móvil](docs/capturas/02_carta_del_dia.jpg) |
| ![Ventanilla con los documentos](docs/capturas/03_ventanilla.jpg) | ![Modo inspeccionar](docs/capturas/04_inspeccionar.jpg) |
| ![Escáner de rayos X](docs/capturas/05_escaner_rayos_x.jpg) | ![Logros](docs/capturas/07_logros.jpg) |
| ![Pasajero en la ventanilla](docs/capturas/06_pasajero.jpg) | ![En euskera](docs/capturas/08_euskera.jpg) |

---

## 🕹️ Cómo se juega

1. Por la mañana llega la **carta del día** en el móvil con las **normas nuevas** y un mensaje de tu familia. Pulsa **Abrir la ventanilla**.
2. El primer pasajero de la cola se acerca y te da su **DNI** y su **tarjeta de embarque**. En el portapapeles tienes las **normas** y las **salidas de hoy**.
3. Revisa los papeles (puedes **inspeccionar** y **preguntar**) y decide:
   - **Aprobar** si todo está en regla.
   - **Denegar** si algo falla.
   - **Detener** a impostores, papeles falsos, fugitivos y a quien intente sobornarte.
4. Si apruebas, su equipaje pasa por el **escáner**: déjalo pasar o **regístralo** si ves algo prohibido.
5. Al final del día, el **resumen**: cobras, pagas los gastos y ves cómo está tu familia.

**Cinco días, tres errores y estás despedido.**

## ⌨️ Controles

| Tecla | Acción |
|---|---|
| **A** | Aprobar / dejar pasar el equipaje |
| **D** | Denegar |
| **G** | Detener (desde el día 3) |
| **Espacio** | Modo inspeccionar |
| **Q** | Preguntar al pasajero |
| **R** | Registrar la maleta (escáner) |
| **1 · 2 · 3 · 4** | Filtros del escáner: color, metal, orgánico, blanco y negro |
| **Intro** | Siguiente paso del tutorial / continuar partida en el menú |
| **Esc** | Pausa (menú en el móvil) |

Todo se puede hacer también con el ratón.

## 📋 Las normas de cada día

| Día | Turno | Normas nuevas |
|---|---|---|
| **1** | Día | El documento no puede estar caducado · el nombre de la tarjeta tiene que ser el del DNI · la tarjeta tiene que ser para hoy · escáner: armas y drogas |
| **2** | Día | El vuelo tiene que estar en las **salidas de hoy** · aparecen los **sobornos** · inspecciones sorpresa |
| **3** | Noche | **Impostores**: la persona tiene que ser la de la foto · el **número de documento** son 8 cifras y una letra · se puede **DETENER** · escáner: munición y bolsitas · vuelos cancelados |
| **4** | Día | Los **extranjeros** necesitan **visado** en vigor · cartel **SE BUSCA** (hay que detener al fugitivo) · escáner: dobles fondos |
| **5** | Noche | Último día: todas las normas a la vez |
| **6+** | Día o noche | **Modo infinito**: más pasajeros y menos tiempo; un día perfecto te perdona un error |

## 🩻 El escáner de rayos X

La imagen se genera por código según lo que lleva cada bulto (maleta con ruedas, mochila, bolsa de deporte o maletín):

| Color | Material | Ejemplos |
|---|---|---|
| 🟠 Naranja | Orgánico | Ropa, papel, comida... y **droga** (marrón muy oscuro) |
| 🟢 Verde | Plástico | Secador, botellas, juguetes |
| 🔵 Azul | Metal | Cables, móvil, llaves... y **armas** (casi negro) |

- **Prohibido:** pistolas, cuchillos, munición, paquetes y bolsitas de droga, y droga escondida en un **doble fondo**.
- Toca el objeto sospechoso para marcarlo (**+5 €**) y pulsa **Registrar**. Registrar una maleta limpia cuesta **5 €**.
- Ojo con lo que despista: un secador parece una pistola, pero es verde.

## 💶 Dinero, familia y sobornos

| Concepto | Euros |
|---|---|
| Cada acierto | **+10 €** |
| Detener a quien había que detener | **+10 €** extra |
| Capturar al fugitivo de SE BUSCA | **+40 €** en total |
| Racha de 3 o más aciertos seguidos | **+5 €** por acierto |
| Alquiler (obligatorio) | **−25 €** |
| Comida | −15 € |
| Calefacción | −10 € |
| Medicinas del abuelo (cuando está enfermo) | −20 € |

Si no pagas la comida, la calefacción o las medicinas, tu familia lo nota. Algunos pasajeros con los papeles mal te ofrecen un **sobre** (20–50 €): si lo aceptas te lo quedas... salvo que el supervisor te vea.

## ⚡ Sucesos imprevistos

- **Vuelo cancelado** (desde el día 3): a media mañana se cancela un vuelo. El panel de salidas y el portapapeles lo marcan en rojo, y quien llegue después con ese vuelo **no puede pasar**.
- **Inspección sorpresa** (desde el día 2): el supervisor vigila a los **3 pasajeros siguientes**. Cada acierto da **+5 €** extra y cada error resta **10 €**.

## 🏁 Finales

| Final | Cómo se consigue |
|---|---|
| 🏆 **Empleado del mes** | Completar los 5 días sin errores y sin aceptar sobres |
| ✅ **Ascendido** | Completar los 5 días con tu familia bien |
| ⚖️ **Investigado** | Llegar al final habiendo aceptado 2 o más sobres |
| ❌ **Despedido** | Cometer 3 errores |
| 💸 **Sin dinero** | No poder pagar el alquiler |
| 🏚️ **Tu familia se ha ido** | Dejar a tu familia sin comida, calefacción o medicinas |

## 🏅 Logros

| Logro | Cómo se consigue |
|---|---|
| Primer día | Termina tu primer turno |
| Ojo de halcón | Termina un día sin ningún error |
| Imparable | Consigue una racha de 5 aciertos seguidos |
| Cara a cara | Detén a un impostor que no se parece a su foto |
| Se busca | Captura al fugitivo del cartel SE BUSCA |
| Rayos X | Encuentra un objeto prohibido en el escáner |
| Incorruptible | Detén a alguien que intenta sobornarte |
| Tentación | Acepta un sobre con dinero |
| Medicina a tiempo | Consigue que el abuelo se cure |
| Ascendido | Completa los 5 días |
| Empleado del mes | Completa los 5 días sin errores y sin sobres |
| Cuentas pendientes | Acaba investigado por Asuntos Internos |
| Adicto al trabajo | Llega al día 8 en el modo infinito |
| Sin pestañear | Acierta los 3 pasajeros de una inspección sorpresa |
| Al día | Deniega a alguien cuyo vuelo se ha cancelado |

## ⚙️ Opciones y guardado

- **Opciones** (en el menú y en la pausa): pantalla completa, calidad gráfica, sincronización vertical, volumen general y volumen de la música.
- **Guardado automático** al empezar cada día: en el menú aparece **CONTINUAR · DÍA N**.
- Se guardan también los logros, el idioma, las opciones y los récords (mejor día y más dinero).

---

## 🛠️ Abrir el proyecto en Unity

1. Instala **Unity 6000.6.0f1** desde Unity Hub.
2. Clona el repositorio:
   ```bash
   git clone https://github.com/Aimarhv/control-de-aeropuerto.git
   ```
3. En Unity Hub: **Añadir → Añadir proyecto desde disco** y elige la carpeta.
4. Abre la escena `Assets/Scenes/Juego.unity` y pulsa **Play**.

**La escena se monta sola:** `Assets/Editor/AutoBuilder.cs` construye la terminal, la cabina, el escáner, los pasajeros, las luces y la interfaz cada vez que cambia su número de versión (`Version`). No hace falta colocar nada a mano.

**Compilar:**
- Windows: menú **Mi juego → Compilar el juego (.exe)**. Sale en `Control de Aeropuerto/`.
- Navegador (CrazyGames): **Mi juego → Optimizar para navegador (WebGL)** y luego **Compilar para navegador (WebGL)**. Sale en `Web/Control de Aeropuerto/` (Brotli, unos 24 MB).
- Navegador (itch.io): **Mi juego → Compilar para navegador (itch.io, gzip)**. Sale en `Web/itchio/`.

**Atajos de pruebas (solo en el editor):** `F1`–`F5` en la carta del día saltan a ese día, `F7` mete una pistola en la maleta del pasajero actual, `F8` termina el día de golpe y `F12` hace una captura en alta resolución.

### Personajes de Mixamo

Los personajes y animaciones son de **[Mixamo](https://www.mixamo.com)** y **no están en el repositorio**: pesan unos 1,7 GB y su licencia no permite redistribuirlos sueltos.
**Sin ellos el proyecto funciona igual**, con muñecos hechos con piezas. Para tener los personajes de verdad:

1. Descarga de Mixamo (formato **FBX for Unity**, *With Skin*) los personajes que quieras y ponlos en `Assets/Modelos/Personajes/`. Nombres que usa el juego: `DependienteBates`, `DependienteMaterial`, `DependienteObjetos`, `DependienteSkate`, `HombreJames`, `HombreLeonard`, `HombreRemy`, `HombreTraje`, `MujerKate`, `MujerLouise`, `MujerMaletin`, `MujerMegan`, `MujerRubia`, `Personaje` y `Policia` (este último hace de guardia).
2. El personal va en `Assets/Modelos/Personal/`: `Agente.fbx` (cabina) y `Operadora.fbx` (escáner).
3. Las animaciones (*Without Skin*) van en `Assets/Modelos/Animaciones/`: `Idle.fbx`, `Walk.fbx`, `Sentado.fbx` y `Tecleando.fbx`.
4. Al volver a Unity, `ModelSetup.cs` los configura solos: humanoides, texturas, materiales URP, IK y forma de andar de cada uno.

---

## 🔧 Cómo está hecho

- **Escena por código:** la terminal entera (paredes, ventanal, pilares, tiendas, cabina, cola, escáner, avión, exterior, vestíbulo de salida, mobiliario...) se construye desde `SceneContent.cs` con primitivas y materiales URP, texturas generadas por código (terrazo, paneles, hormigón, cielo) e iluminación con focos, sondas de reflexión, SSAO y sombras suaves.
- **Pasajeros:** generador de identidades, documentos y fallos (`TravelerGen.cs`) con nombres y apellidos aleatorios, impostores que usan la cara de otro personaje y respuestas a las preguntas.
- **Animación:** personajes humanoides de Mixamo con controladores por personaje, **IK de la mirada** (`MiradaIK.cs`) y **IK de la mano** para coger la maleta (`AgarreMaleta.cs`), y gente de fondo (`Figurante.cs`).
- **Escáner de rayos X:** `RayosXImagen.cs` pinta cada objeto por capas según su material y su densidad, como un escáner real.
- **Interfaz:** UI Toolkit (`Control.uxml` + `Control.uss`), con el móvil como menú y transiciones animadas.
- **Idiomas:** diccionario propio (`Textos.cs`, unas 500 frases) y `ArabicShaper.cs` para unir las letras árabes en los carteles 3D (`TextMesh`).
- **Audio:** sonidos grabados (`Resources/Sonidos`) y sonidos sintetizados por código (`AirportAudio.cs`).
- **Publicación:** `Branding.cs` pone nombre, versión, icono y ventana, y compila el `.exe` y la versión web. `OptimizarWeb.cs` deja la versión de navegador en unos 24 MB (mallas comprimidas, texturas *crunch* y calidad ligera) sin tocar la de Windows.

## 📂 Estructura del proyecto

```
Assets/
├── Scripts/                 Lógica del juego
│   ├── SecurityGame.cs        Partida: días, cola, decisiones, sucesos, dinero, guardado
│   ├── SecurityUI.cs          Interfaz: documentos, normas, tutorial, pausa
│   ├── SecurityUI.Extra.cs    Opciones, logros, créditos, rachas
│   ├── TravelerGen.cs         Pasajeros, documentos, vuelos y normas de cada día
│   ├── Story.cs               Familia y cartas de cada mañana
│   ├── RayosXImagen.cs        Imagen del escáner de rayos X
│   ├── EscanerUI.cs           Pantalla del escáner y filtros
│   ├── BagBuilder.cs          Equipajes en 3D
│   ├── Person.cs              Pasajeros: andar, girar, equipaje
│   ├── AgarreMaleta.cs        IK de la mano para coger la maleta
│   ├── MiradaIK.cs            IK de la mirada
│   ├── Figurante.cs           Gente sentada y paseando
│   ├── CameraRig.cs           Cámara de la cabina y del escáner
│   ├── DayNight.cs            Turno de día y de noche
│   ├── AvionRodando.cs        Avión moviéndose por la pista
│   ├── AirportAudio.cs        Ambiente, megafonía, efectos y música
│   ├── Loc.cs / Textos.cs     Traducciones (es, eu, en, ar)
│   ├── ArabicShaper.cs        Árabe en los carteles 3D
│   ├── WorldText.cs           Texto 3D nítido
│   ├── Logros.cs / Ajustes.cs Logros y opciones
│   └── PhotoStudio.cs         Fotos de los DNI
├── Editor/                  Montaje automático
│   ├── AutoBuilder.cs         Reconstruye la escena cuando cambia la versión
│   ├── SceneContent.cs        Toda la terminal, la cabina, el escáner y la interfaz
│   ├── ModelSetup.cs          Prepara los personajes de Mixamo
│   ├── Texturas.cs            Texturas generadas por código
│   ├── Branding.cs            Nombre, icono y compilación (Windows y web)
│   ├── OptimizarWeb.cs        Ajustes para que la versión web pese poco
│   └── CapturaVista.cs        Capturas de la escena (depuración)
├── UI/                      Control.uxml, Control.uss y tema
├── Resources/               Sonidos y fuente árabe (Tajawal)
├── Modelos/                 Controladores de animación (los FBX de Mixamo no se suben)
└── Scenes/Juego.unity
docs/                        Portada, capturas, icono y textos para la tienda
```

---

## 🙌 Créditos

- **Programación, diseño, escenario y textos:** Aimar ([@Aimarhv](https://github.com/Aimarhv)) · DAM 2.
- **Personajes y animaciones:** [Mixamo](https://www.mixamo.com) (Adobe).
- **Sonidos grabados:** [FilmCow Recorded SFX](https://filmcow.itch.io/filmcow-sfx) (uso libre) y [Kenney](https://kenney.nl) (CC0).
- **Voces de megafonía y murmullo:** generadas con [Piper TTS](https://github.com/rhasspy/piper) (voces de dominio público, CC0, CC BY 4.0 y CC BY-SA 4.0).
- **Fuente árabe:** Tajawal (SIL Open Font License).
- Detalle de los sonidos en [`Assets/Resources/Sonidos/CREDITOS.txt`](Assets/Resources/Sonidos/CREDITOS.txt).
- Hecho con **Unity 6**.

## 📄 Licencia

El **código** de este repositorio está bajo licencia **MIT**: consulta [LICENSE](LICENSE).
Los **recursos de terceros** (personajes de Mixamo, sonidos, voces y la fuente Tajawal) mantienen sus propias licencias, indicadas en los créditos.

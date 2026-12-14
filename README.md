
# WakeUp

![Estado](https://img.shields.io/badge/Estado-En%20desarrollo-orange)
![Motor](https://img.shields.io/badge/Motor-Unity%206-black)
![Lenguaje](https://img.shields.io/badge/Lenguaje-C%23-blue)
![Plataforma](https://img.shields.io/badge/Plataforma-PC-lightgrey)

## 📖 Descripción

**WakeUp** es un videojuego de terror y supervivencia en primera persona desarrollado por un equipo de cuatro estudiantes de segundo curso del Ciclo Formativo de Grado Superior en Desarrollo de Aplicaciones Multiplataforma (DAM), como parte de la asignatura Proyecto Intermodular.

El jugador deberá explorar las instalaciones de un antiguo orfanato abandonado, resolver acertijos y descubrir los secretos que esconde el edificio mientras intenta sobrevivir a una criatura que acecha sus pasillos.

La oscuridad, el sonido y la exploración son elementos fundamentales de la experiencia. La criatura es ciega, pero posee una gran sensibilidad auditiva, por lo que cualquier ruido puede revelar la posición del jugador.

## 🎮 Controles

| Tecla | Acción |
|---|---|
| W, A, S, D | Movimiento |
| Ratón | Control de la cámara |
| Shift izquierdo | Correr |
| Ctrl izquierdo | Agacharse |
| Espacio | Saltar |
| E | Interactuar |
| ESC | Menú de pausa |

## 🧩 Características principales

- Exploración en primera persona.
- Ambientación de terror en un orfanato abandonado.
- Inteligencia artificial enemiga basada en la detección de sonidos.
- Sistema de sigilo y persecución.
- Interacción con puertas y elementos del escenario.
- Sistema de inventario.
- Resolución de acertijos.
- Sistema de salud y daño.
- Ataques normales y críticos del enemigo.
- Efectos visuales según el estado de salud del jugador.
- Sistema de muerte y reaparición.
- Guardado y carga de partidas.
- Audio espacial 3D.
- Oclusión acústica a través de paredes y puertas.
- Menú principal, menú de pausa y pantalla de muerte.
- Configuración de volumen, sensibilidad del ratón y brillo.

## 👹 Inteligencia artificial

El enemigo principal de WakeUp es una criatura ciega capaz de detectar los sonidos generados por el jugador.

Su comportamiento se divide en diferentes estados:

- **Patrulla:** recorre las instalaciones buscando posibles amenazas.
- **Sospecha:** reacciona ante los sonidos detectados.
- **Investigación:** se dirige hacia la última posición del ruido.
- **Persecución:** intenta alcanzar al jugador.
- **Búsqueda:** explora la zona tras perder su rastro.
- **Ataque:** realiza ataques normales o críticos cuando el jugador está a su alcance.

El jugador deberá controlar sus movimientos y evitar generar ruido innecesario para aumentar sus posibilidades de supervivencia.

## 🔊 Sistema de sonido

El sonido desempeña un papel fundamental tanto en la ambientación como en las mecánicas del videojuego.

- Pisadas del monstruo sincronizadas con sus animaciones.
- Respiración dinámica según su estado.
- Gruñidos de alerta, persecución y ataque.
- Sonidos de impacto.
- Sonidos de apertura y cierre de puertas.
- Audio posicional en tres dimensiones.
- Atenuación y filtrado del sonido mediante obstáculos.

## 🛠️ Tecnologías utilizadas

| Tecnología | Uso |
|---|---|
| Unity 6 | Motor de desarrollo |
| C# | Programación |
| Universal Render Pipeline (URP) | Renderizado gráfico |
| Unity NavMesh | Navegación e inteligencia artificial |
| Unity Input System | Gestión de controles |
| TextMeshPro | Interfaces de usuario |
| Unity Audio Mixer | Gestión y procesamiento de audio |
| Git y GitHub | Control de versiones |
| UnityYAMLMerge | Resolución de conflictos de escenas y prefabs |
| Trello | Organización y planificación del proyecto |

## 📂 Estructura del proyecto

```text
WakeUp/
├── Assets/
│   ├── _WakeUp/
│   │   ├── Animations/
│   │   ├── Audio/
│   │   ├── Data/
│   │   ├── Fonts/
│   │   ├── Images/
│   │   ├── Materials/
│   │   ├── Models/
│   │   ├── Prefabs/
│   │   ├── Scenes/
│   │   ├── Scripts/
│   │   └── Textures/
│   └── ThirdParty/
├── Packages/
├── ProjectSettings/
├── doc/
└── README.md
```

## 🚀 Instalación y ejecución

1. Clonar el repositorio:

   ```bash
   git clone https://github.com/pdurang10/WakeUp.git
   ```

2. Abrir Unity Hub.
3. Añadir la carpeta del proyecto.
4. Abrir el proyecto con Unity 6000.6.0f1.
5. Esperar a que Unity importe los recursos.
6. Abrir la escena `MenuPrincipal`.
7. Pulsar el botón Play para iniciar el videojuego.

## 📋 Estado del desarrollo

El proyecto se encuentra actualmente en desarrollo activo.

Se están implementando nuevas mecánicas, ampliando el contenido jugable, corrigiendo errores y mejorando la experiencia general del jugador.

## 👥 Equipo de desarrollo

Proyecto desarrollado por cuatro estudiantes de segundo curso de Desarrollo de Aplicaciones Multiplataforma (DAM).

- Curso académico: 2026/2027.
- Asignatura: Proyecto Intermodular.
- Tipo de proyecto: Videojuego de terror y supervivencia.

## 📜 Créditos

WakeUp utiliza recursos propios y recursos de terceros empleados durante el desarrollo del videojuego, sujetos a sus respectivas licencias.

Este proyecto ha sido desarrollado con fines académicos y educativos.

---

**WakeUp — El silencio puede ser tu única salvación.**

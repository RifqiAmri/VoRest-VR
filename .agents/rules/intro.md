---
trigger: always_on
---

# VR Hunting Project

## Overview
This project is a **Virtual Reality (VR) hunting simulation** built with **Unity**. Players can explore a VR environment and hunt animals using a VR firearm. The hunting system is based on a raycast shooting mechanic, where only animals with the `Huntable` script attached can be killed.

The project demonstrates the implementation of VR interactions using the **XR Interaction Toolkit**, including weapon handling, shooting, and object interaction.

## Features
- 🎮 VR gun interaction
- 🔫 Raycast-based shooting system
- 🦌 Huntable animal system
- 🎯 Selective hit detection using the `Huntable` component
- 🥽 VR interaction powered by XR Interaction Toolkit

## Gameplay
1. Equip the VR gun.
2. Aim at an animal.
3. Pull the trigger to shoot.
4. If the target has the `Huntable` script attached, it will be eliminated.
5. Non-huntable objects are ignored by the hunting system.

## Technologies Used

| Technology | Purpose |
|------------|---------|
| Unity | Game Engine |
| XR Interaction Toolkit | VR interactions and controller support |
| C# | Gameplay scripting |

## Project Structure

```text
Project/
├── Assets/
│   ├── Materials/        # Materials used by models
│   ├── Models/           # Animal, weapon, and environment models
│   ├── Prefabs/          # Reusable game objects
│   ├── Scenes/           # Unity scenes
│   ├── Scripts/
│   │   ├── VRGun.cs      # VR shooting logic
│   │   └── Huntable.cs   # Makes an animal huntable
│   ├── Settings/         # Project settings assets
│   ├── XR/               # XR Origin and VR-related assets
│   └── XRI/              # XR Interaction Toolkit resources
├── Packages/             # Unity package dependencies
├── ProjectSettings/      # Unity project settings
└── README.md
```

## Requirements

- Unity
- XR Interaction Toolkit package
- VR headset supported by Unity OpenXR

## Future Improvements

- Animal movement and AI
- Health system instead of instant elimination
- Sound effects and particle effects
- Hunting score system
- Multiple weapon types
- Better environment interactions

## Author

Developed as a learning project to explore Virtual Reality development using Unity and the XR Interaction Toolkit.
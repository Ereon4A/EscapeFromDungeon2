# Escape From Dungeon

A survival horror game built in Unity (C#) as a bachelor's thesis project.

## Overview

The player wakes up on the 100th floor of a dungeon and must fight their way
up to the surface, floor by floor, while being hunted by AI-controlled enemies.

## Key Features

- **Procedural Level Generation** — Each floor is generated using a cellular
  automata algorithm, guaranteeing a unique, fully solvable maze layout every run.
- **Enemy AI (FSM)** — Enemies use a finite state machine with 360° raycast-based
  vision. They patrol when the player is out of sight and switch to a hunting
  state once there's a clear line of sight to the player.
- **Item System** — 4 chests are placed on each floor, equidistant from each
  other and from the player's spawn point, containing the floor map, flashlight
  batteries, or adrenaline.
- **Survival Mechanics** — Limited flashlight battery and health system add
  tension to exploration.

## Tech Stack

- Unity (C#)
- Object-Oriented Programming (OOP)
- Cellular Automata (procedural generation)
- Finite State Machine (enemy AI)
- Raycast-based detection system

## About

This project was developed as a thesis at Taras Shevchenko National University
of Kyiv, with full technical documentation covering architecture, UML diagrams,
and system design.

## Note

Some large texture assets are tracked via [Git LFS](https://git-lfs.github.com/).

# The Wizard's Apprentice

Immersive VR procedural-training app for Meta Quest, set in a school of magic.
UE Virtual and Mixed Reality – M2 E3A MMVAI – Université Évry Paris-Saclay – 2026-2027.
Group: Nour ISSA, Diana ALKHATEEP, Jihane NHARI.

The user holds the controller as a wand and follows a short guided lesson:

1. **Pick up the wand** – grab it from its stand (either hand).
2. **Levitation** – distance-grab a feather onto a pedestal.
3. **Potion brewing** – follow a 4-step recipe; the order is checked and errors counted.
4. **Spell casting** – draw a circle, zigzag or triangle ($1 gesture recognizer) to cast a spell.
5. **Results** – time per station, errors and recognition rate; restart the lesson.

## Tech

- Unity (LTS) + XR Interaction Toolkit, built from the XRI Examples project
- Meta Quest standalone build (Android), teleport-only locomotion
- [$1 Unistroke Recognizer](https://github.com/dli7319/unity-dollar-recognizer) (BSD-3) for the spell gestures
- Free fantasy assets only (no official Harry Potter names, logos, music or models)

## Repository layout

| Path | Content |
|------|---------|
| `docs/` | Design documents, setup guide, Session 3 implementation guide, user-test protocol |
| `Assets/Scripts/` | All C# scripts (lesson, stations, UI, logging) + the $1 recognizer from GitHub (`ThirdParty/`) |
| `Assets/Editor/WizardSceneBuilder.cs` | Menu items that configure the project for Quest and build the classroom scene |
| `tools/analyze_results.py` | Summarises the `results.csv` files from the user tests |
| `THIRD_PARTY_NOTICES.md` | Licenses of reused code |
| Unity project (root) | Created in Session 2 from the XR Interaction Toolkit Examples |

## Planning

| Session | Deliverable |
|---------|-------------|
| 1 | Design document V1 + provisional planning (`docs/Session1_Design_Document_V1.pdf`) |
| 2 | First prototype running on the headset |
| 3 | Complete system |
| 4 | Demonstration, final design document, technical document |

## Status

All scripts for the complete lesson are written (Session 3): see `docs/Session3_Implementation.md`.
They still need to be imported in Unity, compiled and tested on the Quest.

## Setup (Session 2)

1. Install Unity Hub and a Unity LTS version with the **Android Build Support** module (incl. OpenJDK and Android SDK/NDK).
2. Clone the [XR Interaction Toolkit Examples](https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples) project and copy its contents into this repository's root.
3. Open it in Unity, switch the platform to **Android**, enable **OpenXR** with the **Meta Quest** feature group in *Project Settings → XR Plug-in Management*.
4. Enable developer mode on the Quest, connect it by USB, and use *Build And Run* to check an empty scene runs on the headset.
5. Run `git lfs install` once before committing art or audio assets.

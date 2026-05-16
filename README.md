# Speed Clone

A Unity racing game prototype focused on gameplay systems, modular architecture, and editor tooling for faster content iteration.

This project was built to practice production-style Unity development beyond basic gameplay scripting. In addition to core racing features, it includes internal tools for scene setup, content catalog generation, and workflow automation.

## Overview

`Speed Clone` is a Unity project structured around reusable runtime modules and editor-side utilities. The main goal of the project is to build a solid technical foundation for a racing game while improving the speed of content creation and testing.

The project emphasizes:

- Unity gameplay programming with C#
- Modular runtime systems
- Scene and content setup automation
- Game UI and flow management
- Vehicle and race-related systems
- Internal editor tooling for development efficiency

## Technical Focus

This repository is especially focused on the kind of work commonly needed in game production:

- Building gameplay and race systems in Unity
- Organizing code into clear runtime modules
- Creating internal editor tools to reduce repetitive setup work
- Managing data-driven content such as cars and maps
- Supporting scalable iteration for scenes, menus, and race flow

## Project Structure

The project is organized into standard Unity folders such as:

```text
Assets/
  Editor/
  Resources/
  Scenes/
  Scripts/
    Runtime/
      AI/
      Core/
      Data/
      Input/
      Race/
      UI/
      Vehicle/
Packages/
ProjectSettings/
Docs/
```

## Key Systems

The runtime code is separated into feature-oriented modules to keep responsibilities clear and make the project easier to scale.

### Runtime Modules

- `AI` for gameplay decision or opponent-related logic
- `Core` for shared systems and game flow foundations
- `Data` for structured game content and configuration
- `Input` for player control handling
- `Race` for race flow and gameplay rules
- `UI` for menu, HUD, and interface behaviors
- `Vehicle` for car-related gameplay behavior

## Editor Tooling

One of the main strengths of this repository is its editor-side tooling. The project includes custom builders and bootstrap utilities designed to speed up development and reduce manual setup inside Unity.

Examples of editor tooling in the project include:

- `CarCatalogBuilder`
- `MapCatalogBuilder`
- `CatalogAutoRebuilder`
- `MainMenuSceneBuilder`
- `RaceFlowSceneBuilder`
- `RaceMapScene2Builder`
- `StartGridLineupSceneBuilder`
- `IntroTestSceneBuilder`
- `OnlineLobbySceneBuilder`
- `TrackVisualAssetBootstrap`
- `OnlineNetworkAssetsBootstrap`
- `BoostNitroAnimationBuilder`

These tools were created to support:

- Faster scene generation and testing
- Repeatable setup for game content
- Better consistency across menus and gameplay scenes
- Reduced manual work during iteration

## Why This Project Matters

This project represents more than a small gameplay demo. It reflects my interest in building game systems and development tools in a collaborative, production-minded way.

Instead of only focusing on visible gameplay, I also invested in:

- project organization
- development workflow improvement
- reusable systems
- internal tooling for efficiency

That balance between gameplay implementation and tool support is the main reason I use this repository as a representative Unity project.

## Tools and Technologies

- Unity Engine
- C#
- Unity Editor scripting
- Data/content setup workflows
- Scene-building automation

## What I Learned

Through this project, I improved my understanding of:

- structuring medium-sized Unity projects
- separating runtime and editor responsibilities
- building custom tooling to support production
- organizing content pipelines for faster iteration
- writing reusable C# systems for game development

## Planned Improvements

The project is still evolving. Possible next steps include:

- adding gameplay screenshots and demo video
- documenting the race loop and gameplay features in more detail
- adding setup instructions for required Unity version and packages
- improving technical documentation for each runtime module
- expanding testing scenes for faster validation

## Getting Started

1. Clone the repository.
2. Open the project with Unity.
3. Let Unity import packages and project settings.
4. Open the main scene or test scenes in `Assets/Scenes`.
5. Use the custom editor tools to rebuild content or scenes when needed.

## Notes

- This repository is intended as a technical Unity project showcasing gameplay systems and editor tooling.
- Some features may still be under active iteration as the project continues to grow.

## Contact

If you are reviewing this repository for internship or junior Unity developer opportunities, I would be happy to explain the architecture, tooling decisions, and systems I implemented in more detail.

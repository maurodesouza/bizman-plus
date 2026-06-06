# BizMan+

## Overview

I am a big fan of Big Ambitions, but one aspect that always bothered me was the late-game management experience. As the number of warehouses, factories, and companies grows, the UI becomes difficult to manage efficiently. Important management screens lacked filtering, sorting, and organizational tools.

On June 4th, 2026, the developers released a major update that introduced both UI improvements and official modding support. While the new filters improved some parts of the game, many important management screens still lacked proper filtering and organization features. Seeing the release of mod support motivated me to attempt building my own solution.

## Motivation

The goal was to create quality-of-life improvements for players managing large business empires, especially through better filtering, organization, and navigation tools.

## Technical Investigation

Before writing any meaningful code, a significant amount of time was spent learning the game's modding ecosystem. This included:

- Installing the .NET CLI and setting up a development environment
- Learning the basics of C# specifically for modding purposes
- Using ILSpy to inspect game assemblies and understand how the game was structured internally
- Downloading and analyzing existing community mods from Nexus Mods to understand how other mod authors interacted with the game
- Studying the newly released modding SDK and its available examples
- Experimenting with Unity concepts despite having no prior game development experience

## What I Tried

Over the course of two intensive days, I attempted to create several prototypes and experiments, including:

- Exploring ways to access game data
- Investigating how to retrieve information about owned companies, warehouses, and factories
- Looking for ways to identify warehouse metadata and distinguish different building types
- Attempting to reuse existing UI components provided by the game
- Experimenting with custom prefabs and UI elements
- Testing various SDK features to determine whether the desired functionality was possible

## Challenges

Several major obstacles were encountered:

- The SDK was very new and had limited documentation
- Many systems were undocumented or unclear
- Accessing game data was not straightforward
- Reusing existing UI components was difficult
- Important APIs and workflows were either missing or poorly documented
- It was often unclear whether a limitation came from personal inexperience or from the SDK itself
- The learning curve was particularly steep, as this was my first experience with C#, Unity, and game modding in general.

## Current Status

After two intensive period of experimentation, research, and prototyping, no satisfactory path forward was found. Rather than continue investing time into a project with uncertain feasibility, development was paused indefinitely.

The project served as a learning experience and exploration of the game's new modding ecosystem. While the project is currently paused, the repository remains available as a record of the investigation and experimentation process.
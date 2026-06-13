# CatDot Engine

A modern game engine built with .NET. Better than Godot.

## Features

- **GUI Editor** with hierarchy, inspector, viewport, console
- **Multi-language scripting** - C#, Python, Gleam, Nim
- **Discord integration** - Rich presence, lobbies
- **Godot import** - Import .tscn scenes, GDScript, resources
- **MCP support** - Model Context Protocol for AI
- **File manager** - Import/export assets
- **Modern installer** - Animated cat clouds, user/all-users install

## Install

`ash
scoop bucket add osamitools https://github.com/838288383838383/osamitools
scoop install osamitools/catdot
`

Or download the [installer](https://github.com/838288383838383/osamitools/releases) directly.

## Building from Source

Requires .NET Core 3.1 SDK.

`ash
dotnet build CatDot.sln -c Release
`

## Project Structure

`
src/
  CatDot.Core/          Engine core
  CatDot.Editor/        GUI editor (Eto.Forms)
  CatDot.ECS/           Entity Component System
  CatDot.Scene/         Scene graph
  CatDot.Rendering/     OpenGL renderer
  CatDot.Scripting/     Multi-language bindings
  CatDot.Discord/       Discord SDK
  CatDot.Importers/     Godot project importer
  CatDot.FileManager/   Asset management
  CatDot.MCP/           Model Context Protocol
tools/
  CatDot.CLI/           Command line interface
installer/
  CatDot.Setup/         Self-contained EXE installer
`

## Links

- [Scoop Bucket](https://github.com/838288383838383/osamitools) - Install via Scoop
- [Downloads](https://github.com/838288383838383/osamitools/releases) - EXE installer
- [Issues](https://github.com/838288383838383/catdot-engine/issues)

## License

MIT | Apache 2.0 - (c) osami corp

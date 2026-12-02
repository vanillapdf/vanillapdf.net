# Installation

## Add the package

vanillapdf.net is published on [NuGet](https://www.nuget.org/packages/vanillapdf.net):

```sh
dotnet add package vanillapdf.net
```

The package depends on the native `vanillapdf` package, which ships the
platform-specific native libraries. No native tooling is required.

## Supported frameworks

The package targets .NET Standard 2.0 and .NET 10.0, so it runs on:

- .NET Framework 4.6.1 or newer
- .NET Core 2.0 or newer, and .NET 5 or newer
- Mono

On .NET 10 and newer the library is AOT-compatible and trimmable.

## Supported platforms

| Operating system | Architectures |
|------------------|---------------|
| Windows | x86, x64, ARM64 |
| Linux | x64, ARM64 |
| macOS | x64, ARM64 |

## Versioning

The binding follows [Semantic Versioning](https://semver.org/), and its major
and minor version track the native `vanillapdf` package it wraps. Each release
pins a specific native version through its NuGet dependency, so restoring the
managed package always pulls a compatible native runtime.

Release notes are published on the
[GitHub Releases](https://github.com/vanillapdf/vanillapdf.net/releases) page.

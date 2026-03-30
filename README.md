<p align="center">
  <img src="https://pastefox.com/PasteFox_1084x1084_icon.png" width="80" height="80" alt="PasteFox" style="border-radius: 16px;">
</p>

<h1 align="center">PasteFox Apps</h1>

<p align="center">
  Official native apps for <a href="https://pastefox.com">PasteFox</a> — share code and text from any device.
</p>

<p align="center">
  <a href="https://pastefox.com">Website</a> · <a href="https://pastefox.com/docs/api">API Docs</a> · <a href="https://github.com/PasteFox/pastefox-apps/issues">Report a Bug</a>
</p>

---

## Apps

| App | Platform | Tech | Status |
|-----|----------|------|--------|
| [Desktop](./desktop) | Windows | C# / WPF / .NET 10 | In Development |
| Mobile | iOS, Android | — | Planned |

## Desktop

Native Windows client with system tray, clipboard monitoring, and browser-based authentication.

```bash
cd desktop
dotnet build
dotnet run
```

See [desktop/README.md](./desktop/README.md) for details.

## API

All apps use the PasteFox REST API:

- **Base URL:** `https://pastefox.com/api/v1`
- **Auth:** `X-API-Key` header or desktop session token
- **Docs:** [pastefox.com/docs/api](https://pastefox.com/docs/api)

## Contributing

1. Fork this repository
2. Create a branch (`git checkout -b my-feature`)
3. Make changes and test locally
4. Submit a pull request

## License

MIT — see [LICENSE](./LICENSE)

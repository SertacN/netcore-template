# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and versions follow
[Semantic Versioning](https://semver.org/).

## [0.5.0] - 2026-12-21

### Added

- `create-user` command: creates a confirmed admin or user from the server; the password is
  asked for without showing it, and follows the same rules as sign-up
- `migrate` command: applies the migrations and exits, for use as a deploy step
- Architecture tests: the layer rules, and "features never reach into each other", are
  checked on every `dotnet test`

## [0.4.0] - 2026-12-19

### Added

- Image uploads (max 5 MB): decoded, turned upright, downsized to 2048 px and re-encoded
  as WebP; a file that is not really an image is refused with `invalid_image`
- Uploaded files live in one folder per user and are served at `/api/uploads/*`

## [0.3.0] - 2026-12-19

### Added

- E-mail templates in the database, one text per language: system mails can be edited and
  translated, and fall back to the built-in text when nothing is saved
- Admin API for e-mails: create, edit and delete templates, list their placeholders,
  preview with sample values, and send to a few users or addresses
- Placeholder checks on save: an unknown or a missing required placeholder is refused

## [0.2.0] - 2026-12-18

### Added

- Reminders, the example module: paging and filtering, tags (many-to-many), a 30-day
  trash with restore and delete forever, and due reminders sent as notifications
- Settings (time zone, language, e-mail notifications), one row per user
- A guest's reminders, tags and settings move into the account on sign-in

### Fixed

- Validation messages are in English on every machine (they followed the OS language)
- The OpenAPI document shows enums as strings, as the API expects them

## [0.1.0] - 2026-12-13

### Added

- Accounts and sessions: e-mail + password with required confirmation, Google / Apple
  sign-in, guest accounts, refresh token rotation with reuse detection, password reset,
  profile, suspend and delete
- Notifications over realtime (SignalR), push (FCM, Expo) and e-mail, with push device
  registration and a test endpoint

[0.5.0]: https://github.com/SertacN/netcore-template/compare/v0.4.0...v0.5.0
[0.4.0]: https://github.com/SertacN/netcore-template/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/SertacN/netcore-template/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/SertacN/netcore-template/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/SertacN/netcore-template/releases/tag/v0.1.0

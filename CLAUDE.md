# JCA Mobile App

.NET MAUI app targeting **iOS and Android**. Today the csproj builds `net10.0-android` only; `net10.0-ios` gets added once the Mac build host is set up. MVVM with CommunityToolkit.Mvvm, Newtonsoft.Json for serialization, Firebase Cloud Messaging (Plugin.Firebase 4.x) for push. Package / bundle ID is `com.jca.mobileapp` (from `ApplicationId`; don't set `package` in `AndroidManifest.xml`).

Pages use compiled bindings (`x:DataType`); keep them on new pages and data templates. Every change should work on both iOS and Android.

## Relationship to Jaguar-Tools

All data comes from the **Jaguar-Tools** ASP.NET Core site (separate repo, `sclark81/Jaguar-Tools`), checked out at
`C:\Users\shawn.clark_jcadm\source\repos\Jaguar-Tools` and added to sessions here via `.claude/settings.json`.

- Production server: `https://tools.jcadm.org`
- Local server (Jaguar-Tools `launchSettings.json`): `https://localhost:58563`, `http://localhost:58564`
- Android emulator reaches the host PC at `10.0.2.2` (same ports)

When changing an API call here, read the matching controller in Jaguar-Tools first. When an endpoint or DTO needs to change, change it in Jaguar-Tools too, and commit each repo separately.

| Mobile service | Server controller (Jaguar-Tools `Controllers/`) | Route |
|---|---|---|
| `AuthService` | `MobileAuthController` | `api/auth/mobile-login`, `mobile-callback`, `refresh`, `revoke` |
| `PushNotificationService` | `MobileDeviceController` | `api/mobile/device/register`, `unregister` |
| `AnnouncementService` | `AnnouncementsController` | `api/mobile/announcement` (GET, `{id}/seen`) |
| `MaintenanceService` | `MobileMaintenanceController` | `api/mobile/maintenance` (GET, GET `{id}`, POST, PUT, `upload-image`) |
| *(none yet)* | `AthleticsController` | `api/athletics/events`, `events/{id}/rsvp` |
| *(none yet)* | `CalendarController` | `api/calendar/events` |

Models in `Models/` mirror the server's `Data/Models/` classes as JSON contracts. Keep property names in sync with the server.

## Auth flow

1. `AuthService.LoginAsync` opens `WebAuthenticator` at `/api/auth/mobile-login`. The server runs Google sign-in and redirects to `com.jca.mobileapp://auth-callback` with `access_token`, `refresh_token`, `expires_in`, `user_email`, `user_name`.
2. Tokens live in `SecureStorage`. The access token is a JWT (issuer `JaguarTools`, audience `JCAMobileApp`, per the server's `appsettings.json`); its role claims are Google Workspace group names.
3. `AuthenticatedHttpClientHandler` attaches `Bearer` tokens, refreshes on expiry or 401, and sends the user to `//LoginPage` if refresh fails.
4. Server mobile endpoints use the `MobileBearer` policy (JWT only); `AnnouncementsController` accepts cookie or JWT.

## Known quirks

- The server address comes from `Services/ApiConfig.cs` only. Release always uses production; Debug uses production unless `ApiConfig.UseLocalServer` is set to true. Build every `HttpClient` on `ApiConfig.CreateInnerHandler()`.
- Certificate validation is skipped only in a Debug build with `UseLocalServer` on (for the local dev cert). Never let that reach Release.
- Android Release builds a signed APK that's sideloaded from the tools site's `/MobileApp` page (Jaguar-Tools serves `{ContentRoot}/Downloads/jca-mobile.apk`). Signing uses `%USERPROFILE%\keystores\jca-mobile.keystore`, alias `jca-mobile`, password in the `JCA_KEYSTORE_PASS` env var. Bump `ApplicationVersion` for every release.
- Push payloads carry `type` (`announcement` / `maintenance`) and `ticketId`; `PushNotificationService` routes taps on those. Android notifications use the `default_channel` channel created in `MainActivity`.
- `.UseFirebase()` is commented out in `MauiProgram.cs`; Firebase is initialized via lifecycle events instead.

## Code conventions

- Use explicit types, not `var` (e.g. `List<MaintenanceTicket> tickets = ...`). Only use `var` where the type can't be named.
- Register new services, view models and pages in `MauiProgram.cs`.
- Wire up an HTTP-calling service through `AuthenticatedHttpClientHandler` the way `MaintenanceService` is.

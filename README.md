# TotpAuthSharp

[![NuGet](https://img.shields.io/nuget/v/TotpAuthSharp?label=NuGet)](https://www.nuget.org/packages/TotpAuthSharp)
[![Downloads](https://img.shields.io/nuget/dt/TotpAuthSharp?label=downloads)](https://www.nuget.org/packages/TotpAuthSharp)
[![CI](https://github.com/SmithSoft-Studios/TotpAuthSharp/actions/workflows/ci.yml/badge.svg)](https://github.com/SmithSoft-Studios/TotpAuthSharp/actions/workflows/ci.yml)
[![Licence: MIT](https://img.shields.io/badge/licence-MIT-blue)](https://github.com/SmithSoft-Studios/TotpAuthSharp/blob/main/LICENSE)

A library for generating and validating time-based one-time password (TOTP) authentication on .NET 10 and .NET 11, compatible with Google Authenticator, Microsoft Authenticator and other RFC 6238 apps.

**Website:** [totpauthsharp.smithsoft.co.za](https://totpauthsharp.smithsoft.co.za/)

```shell
dotnet add package TotpAuthSharp
```

Two-factor sign-in in a few lines: make a secret, show its QR code, check the code the user types.

```C#
using TotpAuthSharp;
using TotpAuthSharp.Helper;

// Enrol: make a secret, keep it with the user, and show them the QR code to scan.
TotpKey key = TotpKey.Generate();
string stored = key.ToBase32();                              // save this, encrypted
var setup = new TotpSetupGenerator(new ZXingQrCodeGenerator()).Generate("My App", "jane@example.com", key);
File.WriteAllBytes("totp-qr.png", setup.QrCodeImageBytes);   // or type in setup.ManualSetupKey

// Sign in: check the six digits the user typed.
var generator = new TotpGenerator();
var validator = new TotpValidator(generator);
bool ok = validator.Validate(TotpKey.FromBase32(stored), "012 345");   // spaces are ignored
```

QR codes are drawn on your own machine: the secret is never sent anywhere. For ASP.NET Core dependency injection,
replay protection, React and Angular front ends and unit testing, see the [usage samples](#usage-samples). Already using
an earlier version? Your code keeps working; see [Moving to TotpKey](#moving-to-totpkey).

# Based On Library
https://github.com/damirkusar/AspNetCore.Totp AspNetCore.Totp

# What's New

## 3.2.0

Everything here is an addition. Code written for earlier 3.x versions behaves the same.

- **Built-in replay protection.** `Verify` checks a code and says whether it is `Valid`, `Invalid` or `AlreadyUsed`. See [sample 5](#5-validate-a-code-at-sign-in-with-replay-protection).
- **Recovery codes** for users who lose their phone: `RecoveryCodes.Generate`, `Hash` and `TryMatch`. See [sample 9](#9-recovery-codes).
- **One-line setup for ASP.NET Core:** `builder.Services.AddTotpAuth()`. Services you register yourself are kept.
- **Naming and compatibility rules** for contributors, in [CONTRIBUTING.md](https://github.com/SmithSoft-Studios/TotpAuthSharp/blob/main/CONTRIBUTING.md).
- **Dependencies:** SkiaSharp and `SkiaSharp.NativeAssets.Linux.NoDependencies` 4.159.0, ZXing.Net.Bindings.SkiaSharp 0.16.25, and `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.0 or later, which ASP.NET Core apps already have.

## 3.1.0

Everything here is an addition. Code written for 3.0 behaves the same, and enrolled users are unaffected.

- **`TotpKey`: standard Base32 keys.** The recommended way to create, store and use a secret. What you store is the same text other TOTP libraries use. See [Moving to TotpKey](#moving-to-totpkey).
- **Setup link for web front ends.** `TotpSetup.SetupUri` and `TotpKey.ToSetupUri` give the `otpauth://` link, so a React, Angular or mobile app can draw its own QR code. See [sample 8](#8-react-angular-and-other-web-front-ends).
- **`TryValidate` accepts the code as text**, so replay protection no longer needs the code parsed first.
- **Issuer in the account label.** Setups made from a `TotpKey` show as "My App:jane@example.com", the form authenticator apps recommend, and keep spaces in the account name. Setups made from a string secret are unchanged.
- **Tested on .NET 11.** The package is still built for .NET 10, and .NET 11 apps can use it as it is.
- **The obsolete downloader types stay.** They were due to be removed in 4.0; they are now kept so existing code still compiles.

### Moving to TotpKey

The methods that take an `accountSecretKey` string use the characters of that string as the key. `TotpSecret.Generate()` returns text that looks like Base32 but is not decoded, so another TOTP library given the same stored text produces different codes. Authenticator apps are not affected. Those methods keep working and are not deprecated.

`TotpKey` uses standard Base32 instead. To move, convert each stored secret once. **Users do not need to enrol again**, because the codes stay the same:

```C#
string converted = TotpKey.FromAccountSecretKey(oldStoredSecret).ToBase32();   // save this instead
TotpKey key = TotpKey.FromBase32(converted);                                   // use this from now on
```

**Record which kind each user has**, for example with a new column. The old and new text can look alike, and reading one as the other gives wrong codes. New users can start on `TotpKey` while existing ones are still being converted.

| Before | With `TotpKey` |
|---|---|
| `TotpSecret.Generate()` | `TotpKey.Generate()`, and store `key.ToBase32()` |
| `generator.GenerateCode(secret)` | `generator.GenerateCode(key)` |
| `validator.Validate(secret, "012345")` | `validator.Validate(key, "012345")` |
| `setupGenerator.Generate(issuer, account, secret, 400, 400)` | `setupGenerator.Generate(issuer, account, key, new TotpSetupOptions { QrCodeWidth = 400, QrCodeHeight = 400 })` |

If you have your own `ITotpGenerator`, `ITotpValidator` or `ITotpSetupGenerator`, it still compiles. Calling it with a `TotpKey` throws `NotSupportedException` until you add those members.

## 3.0.0

- **.NET 10.** The package now targets .NET 10 only. Stay on 2.1.x for .NET 8.
- **`GenerateFromWeb` removed.** It sent the shared secret to quickchart.io. Use `Generate`, which renders the QR code locally.
- **Replay protection.** `TryValidate` returns the time step of the matched code so you can reject a code that has already been used (RFC 6238 section 5.2). See [sample 5](#5-validate-a-code-at-sign-in-with-replay-protection).
- **Codes as text.** `GenerateCode` returns the code as the six-digit string the user sees, including leading zeros ("012345"). `Validate` also accepts the code as a string, ignoring spaces.
- **Secret generation.** `TotpSecret.Generate()` creates a cryptographically random 160-bit secret.
- **Testable clock.** `TotpGenerator` accepts a .NET `TimeProvider`, so tests can pin the time.
- **Tolerance fixed.** `timeToleranceInSeconds` now accepts every 30-second window that falls within it. See [Upgrading from 2.x](#upgrading-from-2x).
- **Dependency injection fixed.** Registering your own `IQrCodeGenerator` is now enough; the factory registration 2.1.0 needed is no longer required.
- **Faster, leaner.** Generating a code is about 2x faster, and validating one allocates 64 bytes instead of about 2.9 KB. Non-square QR codes render about a third faster, and the `QrCodeImage` data URI is built once instead of on every read.
- **Better packaging.** IntelliSense documentation, SourceLink and a symbols package (`.snupkg`) for debugging into the library, and nullable annotations.
- **Dependencies:** SkiaSharp 4.152.1 and `SkiaSharp.NativeAssets.Linux.NoDependencies` 4.152.1. SkiaSharp.QrCode 1.2.0, ZXing.Net 0.16.11 and ZXing.Net.Bindings.SkiaSharp 0.16.24 are unchanged (latest stable).

### Upgrading from 2.x

Code written for 2.1.0 keeps compiling and behaving the same, with these exceptions:

| Change | What to do |
|---|---|
| Requires .NET 10. | Target `net10.0`, or stay on TotpAuthSharp 2.1.x. |
| `GenerateFromWeb` is removed. | Call `Generate` instead. It takes the same arguments apart from `useHttps`. |
| `timeToleranceInSeconds` now accepts every 30-second window it reaches. 2.x ignored tolerances of 30 or less and rounded larger ones to the nearest window, so some values now accept one more window either side: for example 30 (2.x: none, now one), 40 (one, now two) and 75 (two, now three). | Nothing, unless you relied on the old rounding. The default of 60, and 0, 90, 120 and other multiples of 30 from 60 upward, behave exactly as before. A negative tolerance is still treated as zero. |
| Null arguments throw `ArgumentNullException` (with the parameter name) instead of `NullReferenceException`. | Only affects code that catches `NullReferenceException`. |
| `TotpSetupGenerator(IQrCodeGenerator, IQrCodeDownloader)`, `IQrCodeDownloader` and `HttpQrCodeDownloader` are obsolete (CS0618). The downloader is ignored. | Use `new TotpSetupGenerator(qrCodeGenerator)`. Projects that treat warnings as errors must make this change. |

The codes, manual setup keys and QR code contents are identical to 2.1.0, so users who have already enrolled are unaffected. This was checked by running the same program against 2.1.0 and 3.0 and comparing 443 observations.

## 2.1.0

- **Choice of local QR generators.** New `ZXingQrCodeGenerator` (ZXing.Net) alongside the default `SkiaQrCodeGenerator` (SkiaSharp.QrCode). Both render on your server, so the shared secret never leaves it.
- **Verified QR accuracy.** Each generator's output is scanned by the *other* library in the test suite.
- **Linux and Alpine support out of the box** via `SkiaSharp.NativeAssets.Linux.NoDependencies`.
- **Fixes:** UTF-8 encoding of non-ASCII issuer and account names; special characters in account names; non-square QR sizes.
- **`GenerateFromWeb` obsolete** (removed in 3.0).
- **Dependencies:** SkiaSharp.QrCode 1.2.0; ZXing.Net 0.16.11 and ZXing.Net.Bindings.SkiaSharp 0.16.24 added.

## 2.0.0

- Upgraded to SkiaSharp.QrCode 1.0.0.
- Added `IQrCodeGenerator` and `IQrCodeDownloader` so QR generation can be injected or mocked.

# Getting Started

## Installing the package

Open up an existing project, or create a new one. Add a reference to the TotpAuthSharp library. 

.NET Core CLI
```  
dotnet add package TotpAuthSharp
```

PowerShell (Nuget Package Manager)
```
Install-Package TotpAuthSharp
```

Manual entry (.csproj) 
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
    ...
    <ItemGroup>
        <PackageReference Include="TotpAuthSharp" Version="x.x.x" />
    </ItemGroup>
</Project>
```

## Platform support

The package targets .NET 10, works in .NET 10 and .NET 11 apps, and runs on Windows, macOS and Linux. Linux support includes Alpine (musl) and Debian/Ubuntu (glibc) on x64 and ARM64.

No extra NuGet packages or system libraries are needed. The Linux native library is included and does not require `libfontconfig`. Version 3.0.0 was tested on the `mcr.microsoft.com/dotnet/aspnet:10.0-alpine`, `sdk:10.0-alpine` and `sdk:10.0` images.

## Public Namespace Structure

TotpAuthSharp
- `CLASS` TotpGenerator
- `CLASS` TotpValidator
- `CLASS` TotpSetupGenerator
- `CLASS` TotpSecret
- `STRUCT` TotpKey
- `CLASS` RecoveryCodes

TotpAuthSharp.Helper
- `CLASS` SkiaQrCodeGenerator (implements `IQrCodeGenerator`)
- `CLASS` ZXingQrCodeGenerator (implements `IQrCodeGenerator`)
- `CLASS` HttpQrCodeDownloader (obsolete)

TotpAuthSharp.Models
- `CLASS` TotpSetup
- `CLASS` TotpSetupOptions
- `STRUCT` TotpResult
- `ENUM` TotpStatus
- `CLASS` QrCodeImage

TotpAuthSharp.Interface
- `INTERFACE` IQrCodeImage
- `INTERFACE` IQrCodeGenerator
- `INTERFACE` IQrCodeDownloader (obsolete)
- `INTERFACE` ITotpGenerator
- `INTERFACE` ITotpSetup
- `INTERFACE` ITotpSetupGenerator
- `INTERFACE` ITotpValidator

## Using the package

__TotpKey__

Description: A user's key in standard Base32 form. Recommended for new code. Store `ToBase32()` securely against the user.

```C#
var key = TotpKey.Generate();                          // 20 random bytes (160 bits)
string stored = key.ToBase32();                        // save this, encrypted
var loaded = TotpKey.FromBase32(stored);               // throws FormatException if it is not Base32
bool valid = TotpKey.TryFromBase32(stored, out var k); // the same without throwing
var old = TotpKey.FromAccountSecretKey("a secret stored for the string methods");
string link = key.ToSetupUri("My App", "jane@example.com");   // otpauth:// link, no image drawn
```

__TotpSecret__

Description: For the methods that take an `accountSecretKey` string. Creates a cryptographically random secret for a new user, as a Base32 string. Store it securely against the user and pass it as `accountSecretKey` everywhere else.

```C#
var accountSecretKey = TotpSecret.Generate();      // 20 random bytes (160 bits)
var longerSecret = TotpSecret.Generate(32);        // at least 16 bytes
```

__TotpGenerator__

Constructor Parameters: `None` (uses the system clock), or `TimeProvider` (for example a fake clock in tests)

Description: Generates the TOTP code for a user's secret (RFC 6238: HMAC-SHA1, 30-second time step, 6 digits).

```C#
var generator = new TotpGenerator();
string code6 = generator.GenerateCode(key);                  // from a TotpKey
int code = generator.Generate(accountSecretKey);             // 12345 for "012345"
string display = generator.GenerateCode(accountSecretKey);   // "012345", as the app shows it
```

__TotpValidator__

Constructor Parameters: `ITotpGenerator`

Description: Checks a code entered by the user against the codes valid now.

```C#
var validator = new TotpValidator(new TotpGenerator());
bool ok = validator.Validate(key, "012 345");                                   // from a TotpKey
TotpResult result = validator.Verify(key, "012 345", lastUsedTimeStep);         // with replay protection
bool valid = validator.Validate(accountSecretKey, 12345);
bool validText = validator.Validate(accountSecretKey, "012 345");   // text: spaces ignored, six digits required
bool fresh = validator.TryValidate(accountSecretKey, 12345, out long timeStep); // for replay protection
```

`timeToleranceInSeconds` (default 60) allows for clock drift between the server and the phone. Every 30-second window that falls within the tolerance is accepted:

| Tolerance | Windows accepted |
|---|---|
| 0 (or negative) | the current window only |
| 1 to 30 | current and one either side |
| 31 to 60 (default 60) | current and two either side |
| 61 to 90 | current and three either side |

__TotpSetupGenerator__

Constructor Parameters: `None` (uses `SkiaQrCodeGenerator`), or `IQrCodeGenerator`

Description: Generates the setup details a user needs to add your app to an authenticator app. It returns a `TotpSetup` containing the QR code image (PNG bytes and a `data:` URI) and the manual setup key.

```C#
// Default: SkiaSharp.QrCode
var setupGenerator = new TotpSetupGenerator();

// ZXing.Net, your own IQrCodeGenerator, or a mock (using TotpAuthSharp.Helper;)
var setupGenerator = new TotpSetupGenerator(new ZXingQrCodeGenerator());
```

__Choosing a QR generator__

| Generator | Library | Notes |
|---|---|---|
| `SkiaQrCodeGenerator` | SkiaSharp.QrCode | Default. About 2.3 ms per 300x300 code on a desktop CPU. |
| `ZXingQrCodeGenerator` | ZXing.Net | About 3.3 ms per 300x300 code on a desktop CPU. |

Both use error correction level M, render the QR code locally so the shared secret never leaves your server, produce a PNG of the requested size, and work on every supported platform. The test suite checks each one against the other library's decoder.

__Generate__

With a `TotpKey`. `issuer` cannot contain a colon unless `IncludeIssuerInLabel` is false:

```C#
var setup = setupGenerator.Generate("TestCo", "jane.doe@example.co.za", key,
	new TotpSetupOptions { QrCodeWidth = 400, QrCodeHeight = 400 });   // options can be left out
```

With an `accountSecretKey` string:

```C#
var setup = setupGenerator.Generate(
	issuer: "TestCo",
	accountIdentity: "jane.doe@example.co.za",
	accountSecretKey: accountSecretKey
);
```

- `issuer` is written to the otpauth `issuer` parameter, percent-encoded as UTF-8, so spaces and non-ASCII text are kept (for example "TACS UAT").
- `accountIdentity` has its spaces removed, then is percent-encoded.
- `qrCodeWidth` and `qrCodeHeight` default to 300px. If they differ, the code is drawn square at the smaller size and centred.

## Usage Samples

### 1. Register the services (ASP.NET Core dependency injection)

All the classes are stateless, so singletons are safe.

```C#
using TotpAuthSharp.Helper;
using TotpAuthSharp.Interface;

// Optional: pick the QR generator. Without this line, SkiaQrCodeGenerator is used.
builder.Services.AddSingleton<IQrCodeGenerator, ZXingQrCodeGenerator>();

builder.Services.AddTotpAuth();   // ITotpGenerator, ITotpValidator and ITotpSetupGenerator
```

Anything you register yourself is kept, including a `TimeProvider` to use as the clock. Registering each service by hand, as in earlier versions, still works.

### 2. Enrol a user

Create a random secret per user and store it with the user record. Treat it like a password: encrypt it at rest and never log it. Then return the QR code and the manual setup key.

```C#
app.MapPost("/2fa/setup", (ITotpSetupGenerator setupGenerator) =>
{
    var key = TotpKey.Generate();
    // Save key.ToBase32() against the user here (encrypted), marked as "not yet confirmed".

    var setup = setupGenerator.Generate("TACS UAT", "jane.doe@example.co.za", key);

    return Results.Ok(new
    {
        qrCodeImage = setup.QrCodeImage,       // data:image/png;base64,... ready for an <img> tag
        manualSetupKey = setup.ManualSetupKey  // for users who cannot scan
    });
});
```

### 3. Confirm enrolment with the first code

Only switch two-factor authentication on once the user proves their app works. This catches a mistyped manual key or a failed scan. Taking the code as text keeps any leading zeros the user typed.

```C#
app.MapPost("/2fa/confirm", (ITotpValidator validator, CodeRequest request) =>
{
    var key = TotpKey.FromBase32("..."); // load the unconfirmed key for the current user

    if (!validator.Validate(key, request.Code))
        return Results.BadRequest("That code did not match. Check your device clock and try again.");

    // Mark two-factor authentication as enabled for the user here.
    return Results.Ok();
});

public record CodeRequest(string Code);
```

### 4. Show the QR code

As a `data:` URI in a Razor page or view, with no extra endpoint needed:

```html
<img src="@Model.QrCodeImage" width="300" height="300" alt="Scan this QR code with your authenticator app" />
<p>Can't scan it? Enter this key manually: <code>@Model.ManualSetupKey</code></p>
```

Or as a PNG from an endpoint:

```C#
app.MapGet("/2fa/qr.png", (ITotpSetupGenerator setupGenerator) =>
{
    var key = TotpKey.FromBase32("..."); // load the unconfirmed key for the current user
    var setup = setupGenerator.Generate("TACS UAT", "jane.doe@example.co.za", key);
    return Results.File(setup.QrCodeImageBytes, "image/png");
});
```

### 5. Validate a code at sign-in, with replay protection

A code stays valid for its whole time window, so someone who sees it could reuse it. Store the time step of the last code each user signed in with, and reject any code that is not newer.

```C#
app.MapPost("/2fa/verify", (ITotpValidator validator, CodeRequest request) =>
{
    var key = TotpKey.FromBase32("...");   // load the confirmed key for the current user
    long? lastUsedTimeStep = null;         // load the user's last used time step (null if none)

    var result = validator.Verify(key, request.Code, lastUsedTimeStep);
    if (!result.IsValid)                   // result.Status says whether it was Invalid or AlreadyUsed
        return Results.Unauthorized();

    // Save result.TimeStep as the user's last used time step here, and sign in only if that succeeds (see below).
    return Results.Ok();
});
```

Two requests with the same code can arrive at the same moment, and both would pass the check. Let the database decide: sign the user in only if this changes one row.

```sql
UPDATE Users SET LastUsedTimeStep = @timeStep
WHERE Id = @id AND (LastUsedTimeStep IS NULL OR LastUsedTimeStep < @timeStep)
```

Also limit the number of attempts per user. Six digits can be guessed by a program that is allowed to keep trying.

### 6. Without dependency injection (console app or script)

```C#
using TotpAuthSharp;
using TotpAuthSharp.Helper;
using TotpAuthSharp.Models;

var setupGenerator = new TotpSetupGenerator(new ZXingQrCodeGenerator());
var setup = setupGenerator.Generate("TACS UAT", "Jane Doe", TotpKey.Generate(),
    new TotpSetupOptions { QrCodeWidth = 400, QrCodeHeight = 400 });

File.WriteAllBytes("totp-qr.png", setup.QrCodeImageBytes);
Console.WriteLine($"Manual setup key: {setup.ManualSetupKey}");
```

### 7. Unit testing your code

Every service has an interface, so you can mock it (example uses Moq). To test time-based logic against the real generator, pass a `TimeProvider` such as `FakeTimeProvider` from Microsoft.Extensions.TimeProvider.Testing.

```C#
var validator = new Mock<ITotpValidator>();
validator.Setup(v => v.Validate(It.IsAny<string>(), 123456, It.IsAny<int>())).Returns(true);

var qrCodeGenerator = new Mock<IQrCodeGenerator>();
qrCodeGenerator.Setup(g => g.Generate(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>()))
    .Returns(new byte[] { 1, 2, 3 });
var setupGenerator = new TotpSetupGenerator(qrCodeGenerator.Object);

var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1234567890));
var generator = new TotpGenerator(clock);   // generator.GenerateCode("12345678901234567890") == "005924"
```

### 8. React, Angular and other web front ends

Keep TotpAuthSharp on the server and call it from the browser. **Codes must be checked on the server:** a check that runs in the browser can be skipped, and would expose the secret.

Add an endpoint that returns the setup link. The link contains the secret, so require sign-in and HTTPS, and do not cache or log it. Use the `/2fa/confirm` endpoint from sample 3 for the first code.

```C#
app.MapPost("/2fa/setup-link", (HttpContext http) =>
{
    var key = TotpKey.Generate();
    // Save key.ToBase32() against the signed-in user here (encrypted), marked as "not yet confirmed".

    http.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new
    {
        setupUri = key.ToSetupUri("My App", "jane.doe@example.co.za"),
        manualSetupKey = key.ToBase32()
    });
}).RequireAuthorization();
```

React, drawing the QR code with [`qrcode.react`](https://www.npmjs.com/package/qrcode.react):

```tsx
import { useState } from "react";
import { QRCodeSVG } from "qrcode.react";

type Setup = { setupUri: string; manualSetupKey: string };

export function TwoFactorSetup() {
  const [setup, setSetup] = useState<Setup | null>(null);
  const [code, setCode] = useState("");
  const [message, setMessage] = useState("");

  async function start() {
    const response = await fetch("/2fa/setup-link", { method: "POST" });
    if (response.ok) setSetup(await response.json());
    else setMessage("Could not start the setup. Please try again.");
  }

  async function confirm() {
    const response = await fetch("/2fa/confirm", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ code }), // send text, so leading zeros are kept
    });
    setMessage(response.ok ? "Two-factor sign-in is on." : "That code did not match.");
  }

  if (!setup) return <><button onClick={start}>Set up two-factor sign-in</button><p>{message}</p></>;

  return (
    <>
      <QRCodeSVG value={setup.setupUri} size={240} marginSize={4} />
      <p>Can't scan it? Enter this key: <code>{setup.manualSetupKey}</code></p>
      <input value={code} onChange={(e) => setCode(e.target.value)} inputMode="numeric" autoComplete="one-time-code" />
      <button onClick={confirm}>Confirm</button>
      <p>{message}</p>
    </>
  );
}
```

Angular, drawing the QR code with [`qrcode`](https://www.npmjs.com/package/qrcode) (`provideHttpClient()` must be registered):

```ts
import { HttpClient } from "@angular/common/http";
import { Component, inject, signal } from "@angular/core";
import { firstValueFrom } from "rxjs";
import { toDataURL } from "qrcode";

@Component({
  selector: "app-two-factor-setup",
  template: `
    @if (qrCode()) {
      <img [src]="qrCode()" alt="Scan this QR code with your authenticator app" />
      <p>Can't scan it? Enter this key: <code>{{ manualSetupKey() }}</code></p>
      <input #code inputmode="numeric" autocomplete="one-time-code" />
      <button (click)="confirm(code.value)">Confirm</button>
    } @else {
      <button (click)="start()">Set up two-factor sign-in</button>
    }
    <p>{{ message() }}</p>
  `,
})
export class TwoFactorSetupComponent {
  private readonly http = inject(HttpClient);
  readonly qrCode = signal("");
  readonly manualSetupKey = signal("");
  readonly message = signal("");

  async start() {
    try {
      const setup = await firstValueFrom(
        this.http.post<{ setupUri: string; manualSetupKey: string }>("/2fa/setup-link", {}));
      this.manualSetupKey.set(setup.manualSetupKey);
      this.qrCode.set(await toDataURL(setup.setupUri, { width: 240 }));
    } catch {
      this.message.set("Could not start the setup. Please try again.");
    }
  }

  async confirm(code: string) {
    try {
      await firstValueFrom(this.http.post("/2fa/confirm", { code })); // send text, so leading zeros are kept
      this.message.set("Two-factor sign-in is on.");
    } catch {
      this.message.set("That code did not match.");
    }
  }
}
```

If your API uses cookies for sign-in, protect these POST endpoints against cross-site request forgery as you would any other. If you would rather not draw the QR code in the browser, return `setup.QrCodeImage` as in sample 2 and use it as the `src` of an `<img>`.

### 9. Recovery codes

Give users a set of single-use codes when they switch two-factor authentication on, for when they lose their phone. Show the codes once and store only the hashes.

```C#
app.MapPost("/2fa/recovery-codes", () =>
{
    var codes = RecoveryCodes.Generate();                      // 10 codes such as "K7QF-2MXA-9TRC-W4HP"
    var hashes = codes.Select(RecoveryCodes.Hash).ToList();
    // Replace the signed-in user's stored hashes with these here.

    return Results.Ok(codes);
});

app.MapPost("/2fa/recover", (CodeRequest request) =>
{
    string[] hashes = [];   // load the user's stored hashes

    if (!RecoveryCodes.TryMatch(request.Code, hashes, out var matchedHash))
        return Results.Unauthorized();

    // Delete matchedHash here, and sign in only if that removed one row, so each code works once.
    return Results.Ok();
});
```

Capitals, spaces and hyphens do not matter, and a typed O, I or L is read as the digit it looks like. Require sign-in for the first endpoint, and limit attempts on the second.

### Example Implementation

```C#
using System;
using TotpAuthSharp;
using TotpAuthSharp.Interface;
using Microsoft.AspNetCore.Mvc;

namespace AuthApi.Controllers
{
    internal struct UserIdentity
    {
        public int Id { get; set; }
        public string AccountSecretKey { get; set; }
    }
    
    internal static class AuthProvider
    {
        public static UserIdentity GetUserIdentity()
        {
            return new UserIdentity()
            {
                Id = new Random().Next(0, 999),
                AccountSecretKey = TotpSecret.Generate()
            };
        }
    }
    
    [ApiController]
    [Route("[controller]")]
    public class TotpController : ControllerBase
    {
        private readonly ITotpGenerator _totpGenerator;
        private readonly ITotpSetupGenerator _totpQrGenerator;
        private readonly ITotpValidator _totpValidator;
        private readonly UserIdentity _userIdentity;

        public TotpController()
        {
            _totpGenerator = new TotpGenerator();
            _totpValidator = new TotpValidator(_totpGenerator);
            _totpQrGenerator = new TotpSetupGenerator();
            _userIdentity = AuthProvider.GetUserIdentity();
        }

        [HttpGet("code")]
        public string GetCode()
        {
            return _totpGenerator.GenerateCode(_userIdentity.AccountSecretKey);
        }

        [HttpGet("qr-code")]
        public IActionResult GetQr()
        {
            var qrCode = _totpQrGenerator.Generate(
                "TestCo",
                _userIdentity.Id.ToString(),
                _userIdentity.AccountSecretKey
            );
            return File(qrCode.QrCodeImageBytes, "image/png");
        }

        [HttpPost("validate")]
        public bool Validate([FromBody] string code)
        {
            return _totpValidator.Validate(_userIdentity.AccountSecretKey, code);
        }
    }
}
```

# Contributing
See [CONTRIBUTING.md](https://github.com/SmithSoft-Studios/TotpAuthSharp/blob/main/CONTRIBUTING.md) for the compatibility and naming rules.

# License
[MIT License](License.md)

# Contributing to TotpAuthSharp

## Compatibility comes first

People's sign-ins depend on this library, so an update must never break an app or lock out an enrolled user.

1. **Add, never change.** A better way gets new members next to the old ones. Do not remove, rename or change what a published member does, including its default values.
2. **Published names are permanent.** Agree on new public names before writing the code.
3. **New interface members need a default implementation,** so other people's implementations still compile. If there is no sensible default, throw `NotSupportedException` with the type name in the message.
4. **Show the better way first** in the README, and add a migration note when stored data changes. Do not mark the old way `[Obsolete]` just because a newer one exists: the warning breaks builds that treat warnings as errors.
5. **If a recorded-behaviour test fails, fix the code,** not `Golden/published-behaviour.json`.

## Naming

Plain words, British spelling in prose, and the same word for the same thing everywhere.

### Types

| Kind | Rule | Examples |
|---|---|---|
| TOTP concepts | Start with `Totp` | `TotpKey`, `TotpResult` |
| Other concepts | Name the thing itself. Approved so far: `QrCode`, `RecoveryCode` | `RecoveryCodes` |
| Interfaces | `I` + the name of the default class | `ITotpValidator` |
| Settings for a method | End with `Options`; properties use `init` and have defaults | `TotpSetupOptions` |
| Outcome of a check | End with `Result`, with a `Status` enum if there are more than two outcomes. The default value must mean "not accepted" | `TotpResult`, `TotpStatus` |
| QR code renderers | Library name + `QrCodeGenerator` | `ZXingQrCodeGenerator` |

### Namespaces

| Namespace | Contains |
|---|---|
| `TotpAuthSharp` | What an app creates or calls |
| `TotpAuthSharp.Interface` | All interfaces, and nothing else |
| `TotpAuthSharp.Models` | Data passed in or returned |
| `TotpAuthSharp.Helper` | QR code renderers. Do not add other public types |
| `Microsoft.Extensions.DependencyInjection` | `Add...` extension methods only, in a class ending in `Extensions` |

### Methods

| Prefix | Meaning | Example |
|---|---|---|
| `Generate` | Creates something new, or a code | `TotpKey.Generate` |
| `Get...` | Works out a current value | `ITotpGenerator.GetCurrentTimeStep` |
| `Hash` | One-way hash, safe to store | `RecoveryCodes.Hash` |
| `From...` | Static. Reads another format; throws if it is invalid | `TotpKey.FromBase32` |
| `To...` | Converts to another format | `TotpKey.ToBase32` |
| `Validate` | Is it right? Returns `bool` | `ITotpValidator.Validate` |
| `Verify` | Full check. Returns a `Result` | `ITotpValidator.Verify` |
| `Try...` | Returns `bool`, gives details through `out`, and does not throw for bad user input | `RecoveryCodes.TryMatch` |
| `Add...` | Registers services | `AddTotpAuth` |
| `...Async` | Returns a task | (none yet) |

### Parameters and properties

| Name | Use for |
|---|---|
| `key` | A `TotpKey` |
| `accountSecretKey` | A secret as a string, in the original methods only. New members take a `TotpKey` |
| `clientTotp` | The code the user typed, as `string?`, so leading zeros are kept |
| `issuer`, `accountIdentity` | App or company name, and the user's name, email or id |
| `timeStep` | Unix time divided by 30, as `long`. Add words in front to say which: `matchedTimeStep`, `lastUsedTimeStep` |
| `timeToleranceInSeconds` | An `int`, always defaulting to 60 |
| `matched...` | What a `Try...` method found |
| `Is...`, `Include...` | `bool` properties |

Also approved: `base32`, `byteLength`, `bytes`, `code`, `content`, `count`, `hashes`, `height`, `imageBytes`, `includeIssuerInLabel`, `lastUsedTimeStep`, `manualSetupKey`, `matchedHash`, `matchedTimeStep`, `options`, `qrCodeGenerator`, `qrCodeHeight`, `qrCodeWidth`, `services`, `setupUri`, `status`, `timeProvider`, `timeTolerance`, `totpGenerator`, `width`.

Put the unit in the name when the type does not say it (`InSeconds`, `ByteLength`). Write abbreviations as words: `Totp`, `Uri`, `QrCode`.

Some older names do not follow every rule. They stay as they are.

### How this is measured

`PublicApiTests` runs in every CI job, and a pull request cannot be merged while it fails unless an administrator overrides it.

| Checked by a test | Left to the reviewer |
|---|---|
| Any change to a public name, signature or default value | Whether a new word is a good one |
| Type, method and parameter names use the approved words | Whether the name describes what the member really does |
| `Validate`, `Verify`, `Try...`, `From...`, `To...` and `Add...` have the right shape | Clear, plain wording in comments |
| Namespaces, `Options`, `Result` and `bool` property rules | The security rules below |
| New interface members have a default; new methods take a `TotpKey` | |

To use a new word, add it to this page and to the lists in `PublicApiTests` in the same pull request, and explain why no approved word fits.

## Security

- Never put a key, secret or code in an exception message, a log or `ToString()`.
- Compare secrets in constant time and check every candidate, without stopping at the first match.
- Use `RandomNumberGenerator` for anything secret.
- Never send a secret to another service.

## Before opening a pull request

1. Run `dotnet test -c Release`. The build also compares the public API with the last release.
2. If you added public members, `PublicApiTests` fails and shows the difference. Check it against this page, then copy the file it names over `TotpAuthSharp.Tests/Golden/public-api.txt`.
3. Give every public member an XML comment, and test new behaviour, including with an implementation that lacks the new members.
4. Add the change to "What's New" in `README.md`.


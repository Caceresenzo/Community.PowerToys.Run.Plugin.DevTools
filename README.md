A small developer toolbox for PowerToys Run.

- [Install](#install)
- [Usage](#usage)
  - [Hash](#hash)
    - [Example](#example)
  - [UUID](#uuid)
    - [Example](#example-1)
  - [Lorem Ipsum](#lorem-ipsum)
    - [Example](#example-2)
  - [Case Transform](#case-transform)
    - [Example](#example-3)
  - [URL Encoding](#url-encoding)
    - [Example](#example-4)
  - [Slash Conversion](#slash-conversion)
    - [Example](#example-5)
  - [Base64 Conversion](#base64-conversion)
    - [Example](#example-6)
  - [Reverse](#reverse)
    - [Example](#example-7)
  - [Pattern](#pattern)
    - [Example](#example-8)
  - [Chmod](#chmod)
    - [Example](#example-9)
  - [Password](#password)
    - [Example](#example-10)
  - [Number Conversion](#number-conversion)
    - [Example](#example-11)
  - [Saved Entries](#saved-entries)
    - [Example](#example-12)
- [Develop](#develop)
- [Release](#release)

# Install

1. Download [`DevTools-{version}-{arch}.zip`](https://github.com/Caceresenzo/Community.PowerToys.Run.Plugin.DevTools/releases).
2. Unzip it into `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins`.

# Usage

## Hash

Use an algorithm to hash a message.

```
<hash algorithm> <message>
```

Where `<hash algorithm>` can be any (case insensitive) of the following:
- `MD5`
- `SHA1`
- `SHA256`
- `SHA384`
- `SHA512`

### Example

```
> md5 hello
< 5D41402ABC4B2A76B9719D911017C592
```

## UUID

Generate a random UUID.

```
uuid
```

### Example

```
> uuid
< 06bf70d9-70ea-4a66-8772-a43dc4c719f8
```

> [!TIP]
> Press <kbd>space</kbd> to get a new UUID.

## Lorem Ipsum

Generate random Lorem Ipsum text.

```
lorem [<number of repeat>]
```

### Example

```
> lorem 10
< 10 sentences
< 10 paragraphs
< 10 words
```

## Case Transform

Uppercase or lowercase a message.

```
upper <input>
lower <input>
camel <input>
pascal <input>
snake <input>
kebab <input>
space <input>
```

### Example

```
> upper Hello
< HELLO
```

```
> lower Hello
< hello
```

```
> camel Hello World
< helloWorld
< hello World
```

```
> pascal hello World
< HelloWorld
< Hello World
```

```
> snake Hello World
< hello_world
< HELLO_WORLD
```

```
> kebab Hello World
< hello-world
< HELLO-WORLD
```

```
> space Hello_World
< Hello World
< hello world
< HELLO WORLD
```

## URL Encoding

Encode or decode a string for use in a URL.

```
urle <input>
urld <input>
```

### Example

```
> urle Hello/World
< Hello%2FWorld
```

```
> urld Hello%2FWorld
< Hello/World
```

## Slash Conversion

Replace slash to either Window or Unix separators.

```
slash <input>
```

### Example

```
> slash Hello/World
< Hello/World
< Hello\World
```

```
> slash Hello\World
< Hello/World
< Hello\World
```

## Base64 Conversion

Encode or decode a string in Base64.

```
base64e <input>
base64d <input>
```

### Example

```
> base64e Hello World
< SGVsbG8gV29ybGQ=
< SGVsbG8gV29ybGQ
```

```
> base64d SGVsbG8gV29ybGQ=
< Hello World
> base64d SGVsbG8gV29ybGQ
< Hello World
```

## Reverse

Reverse a string.

```
reverse <input>
```

### Example

```
> reverse Hello World
< dlroW olleH
```

## Pattern

Generate a recognizable pattern of a letter always followed by a digit.

```
pattern [<length>]
```

### Example

```
> pattern 25
< a0b1c2d3e4f5g6h7i8j9k0l1m  (alpha)
< a0b1c2d3e4f5a6b7c8d9e0f1a  (hex)
< a1b2c3d4e5f6g7h8i9j1k2m3n  (base58)
```

## Chmod

Explain a numeric file mode for the user, group and other.

```
chmod <mode>
```

### Example

```
> chmod 754
< rwxr-xr--
< u=rwx,g=rx,o=r
< User: rwx   (7 = read, write, execute)
< Group: r-x  (5 = read, execute)
< Other: r--  (4 = read)
```

## Password

Generate a random password. The default length is 16 characters.

```
password [<length>]
```

### Example

```
> password 20
< q7GmR2xKd9TzWb4LpN0v  (alpha)
< k#8Rz!m2Q]v@T5x-Lp9{  (alpha+symbols)
```

## Number Conversion

Convert a number between decimal, hexadecimal, octal and binary.

| Format      | Syntax          |
| ----------- | --------------- |
| Decimal     | `255`           |
| Hexadecimal | `0xff`          |
| Octal       | `0377`, `0o377` |
| Binary      | `0b11111111`    |

Optionally give a width in bits to treat the number as a fixed-size integer: hex, octal and binary show its two's complement bits (zero-padded to the width), and the decimal is shown both unsigned and signed. Any value from `-2^(bits-1)` to `2^bits - 1` is accepted.

```
number <input> [<bits>]
n <input> [<bits>]
```

### Example

```
> n 0xff
< 255
< 0377
< 0b11111111
< 0xff
```

```
> n -1 8
< 255         (unsigned)
< 0xff
< 0377
< 0b11111111
< -1          (signed)
```

```
> n 0xff 8
< 255         (unsigned)
< -1          (signed)
< 0377
< 0b11111111
< 0xff
```

## Saved Entries

Save values you copy often (e.g. a coworker's email address) and copy them back by their key.

```
kv [<key prefix>]
kv add <key> <value>
kv edit
```

- `kv` lists every entry, `kv <prefix>` the entries whose key starts with it (if none does, the entries whose key or value contains it). Press Enter to copy the value.
- `kv add <key> <value>` saves an entry, replacing any existing one with the same key. The key cannot contain spaces, the value can.
- Open the context menu of an entry to delete it (Ctrl+Delete).
- `kv edit` opens the file in your default editor, changes are picked up right away.

Entries are stored in `%APPDATA%\DevTools\saved-entries.json`:

```json
{
  "john": "john.doe@company.com"
}
```

### Example

```
> kv add john john.doe@company.com
< Save john = john.doe@company.com
```

```
> kv jo
< john  (john.doe@company.com)
```

# Develop

Run the script [deploy.ps1](./Community.PowerToys.Run.Plugin.DevTools/deploy.ps1).

The logs will be located at: `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Logs\DevTools`

# Release

Run the script [pack.ps1](./Community.PowerToys.Run.Plugin.DevTools/pack.ps1).

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Community.PowerToys.Run.Plugin.Community.PowerToys.Run.Plugin.DevTools
{
    public interface IDataGenerator
    {
        List<GeneratedValue> GenerateValues(string commandName, string arguments);

        List<Recommandation> Recommand();
    }

    public class GeneratedValue
    {
        public string Value { get; set; }
        public string Title { get; set; }
        public string SubTitle { get; set; }

        /// <summary>
        /// Run when the result is selected, instead of copying <see cref="Value"/>.
        /// </summary>
        public Action OnSelect { get; set; }

        /// <summary>
        /// Query to show after <see cref="OnSelect"/> ran (keeping the window open). If null, the window is closed.
        /// </summary>
        public string QueryAfterSelect { get; set; }

        /// <summary>
        /// If set, a "Delete" entry is added to the context menu. The query is refreshed afterward.
        /// </summary>
        public Action OnDelete { get; set; }
    }

    public class Recommandation
    {
        public string SubCommand { get; set; }
        public string Title { get; set; }
        public string SubTitle { get; set; }
    }

    public class HashDataGenerator : IDataGenerator
    {
        public static readonly ImmutableDictionary<string, Func<byte[], byte[]>> HashAlgorithms =
            ImmutableDictionary.CreateRange([
                KeyValuePair.Create("md5", (byte[] input) => MD5.HashData(input)),
                KeyValuePair.Create("sha1", (byte[] input) => SHA1.HashData(input)),
                KeyValuePair.Create("sha256", (byte[] input) => SHA256.HashData(input)),
                KeyValuePair.Create("sha384", (byte[] input) => SHA384.HashData(input)),
                KeyValuePair.Create("sha512", (byte[] input) => SHA512.HashData(input)),
            ]);

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (!HashAlgorithms.ContainsKey(commandName) || string.IsNullOrWhiteSpace(arguments))
            {
                return null;
            }

            var algorithm = HashAlgorithms.GetValueOrDefault(commandName);

            var inputBytes = System.Text.Encoding.UTF8.GetBytes(arguments);
            var hashBytes = algorithm(inputBytes);

            var hashString = Convert.ToHexString(hashBytes);
            var lowerHashString = hashString.ToLowerInvariant();

            return
            [
                new GeneratedValue { Value = hashString, SubTitle = $"{commandName}({arguments})" },
                new GeneratedValue
                {
                    Value = lowerHashString,
                    SubTitle = $"{commandName}({arguments})",
                },
            ];
        }

        public List<Recommandation> Recommand()
        {
            var recommandations = new List<Recommandation>();

            foreach (var entry in HashAlgorithms)
            {
                var algorithmName = entry.Key.ToLowerInvariant();

                recommandations.Add(
                    new Recommandation
                    {
                        SubCommand = algorithmName,
                        Title =
                            $"{algorithmName} - Hash a string with {algorithmName.ToUpperInvariant()}",
                        SubTitle = $"Example: {algorithmName} <your input>",
                    }
                );
            }

            return recommandations;
        }
    }

    public class UuidDataGenerator : IDataGenerator
    {
        public const string UuidCommandName = "uuid";

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (commandName != UuidCommandName)
            {
                return null;
            }

            return
            [
                new GeneratedValue
                {
                    Value = Guid.NewGuid().ToString("D"),
                    SubTitle = "Version 4: Randomly generated UUID",
                },
            ];
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = UuidCommandName,
                    Title = $"{UuidCommandName} - Generate a random UUID",
                    SubTitle = $"Example: {UuidCommandName}",
                },
            ];
        }
    }

    public class LoremDataGenerator : IDataGenerator
    {
        public const string LoremCommandName = "lorem";

        private static readonly string FirstSentence =
            "Lorem ipsum dolor sit amet, consectetur adipiscing elit";

        private static readonly string[] Words =
        [
            "lorem",
            "ipsum",
            "dolor",
            "sit",
            "amet",
            "consectetuer",
            "adipiscing",
            "elit",
            "sed",
            "diam",
            "nonummy",
            "nibh",
            "euismod",
            "tincidunt",
            "ut",
            "laoreet",
            "dolore",
            "magna",
            "aliquam",
            "erat",
        ];

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (commandName != LoremCommandName)
            {
                return null;
            }

            var repeatCount = 1;
            if (int.TryParse(arguments, out var parsedCount) && parsedCount > 0)
            {
                repeatCount = parsedCount;
            }

            var random = new Random();

            var sentenceRepeatCount = Math.Min(repeatCount, 200);
            var sentencesString = GenerateSentence(random, sentenceRepeatCount);

            var paragraphRepeatCount = Math.Min(repeatCount, 100);
            var paragraphsString = GenerateParagraph(random, paragraphRepeatCount);

            var wordRepeatCount = Math.Min(repeatCount, 10000);
            var wordsString = Generate(random, wordRepeatCount);

            return
            [
                new GeneratedValue
                {
                    Value = sentencesString,
                    Title = $"{sentenceRepeatCount} sentence(s), include the first sentence",
                    SubTitle = $"{sentencesString.Length} character(s)",
                },
                new GeneratedValue
                {
                    Value = paragraphsString,
                    Title = $"{paragraphRepeatCount} paragraph(s), include the first sentence",
                    SubTitle = $"{paragraphsString.Length} character(s)",
                },
                new GeneratedValue
                {
                    Value = wordsString,
                    Title = $"{wordRepeatCount} words(s), fully random",
                    SubTitle = $"{wordsString.Length} character(s)",
                },
            ];
        }

        private static string Generate(Random random, int wordCount)
        {
            var loremWords = Words.OrderBy(_ => random.Next()).Take(wordCount).ToArray();

            return string.Join(" ", loremWords);
        }

        private static string GenerateSentence(Random random, int count)
        {
            var sentences = new List<string>();
            sentences.Add(FirstSentence);

            for (var index = 1; index < count; index++)
            {
                var wordCount = random.Next(5, 15);
                sentences.Add(Generate(random, wordCount));
            }

            return JoinSentences(sentences);
        }

        private static string GenerateParagraph(Random random, int sentenceCount)
        {
            var sentences = new List<string>();
            for (var index = 0; index < sentenceCount; index++)
            {
                var wordCount = random.Next(5, 15);
                sentences.Add(GenerateSentence(random, wordCount));
            }

            return string.Join("\n", sentences);
        }

        private static string JoinSentences(List<string> wordSets)
        {
            var first = wordSets.FirstOrDefault();
            wordSets[0] = first[..1].ToUpperInvariant() + first[1..];

            return string.Join(". ", wordSets) + ".";
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = LoremCommandName,
                    Title = $"{LoremCommandName} - Generate a lorem ipsum text",
                    SubTitle = $"Example: {LoremCommandName} [<number of repeat>]",
                },
            ];
        }
    }

    public partial class CaseDataGenerator : IDataGenerator
    {
        public const string LowerCommandName = "lower";
        public const string UpperCommandName = "upper";
        public const string CamelCommandName = "camel";
        public const string PascalCommandName = "pascal";
        public const string SnakeCommandName = "snake";
        public const string KebabCommandName = "kebab";
        public const string SpaceCommandName = "space";

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (string.IsNullOrWhiteSpace(arguments))
            {
                return null;
            }

            if (commandName == LowerCommandName)
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = arguments.ToLowerInvariant(),
                        SubTitle = $"LOWER({arguments})",
                    },
                ];
            }

            if (commandName == UpperCommandName)
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = arguments.ToUpperInvariant(),
                        SubTitle = $"UPPER({arguments})",
                    },
                ];
            }

            if (commandName == CamelCommandName)
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = ToCamel(arguments),
                        SubTitle = $"CAMEL({arguments})",
                    },
                    new GeneratedValue
                    {
                        Value = ToCamel(arguments, " "),
                        SubTitle = $"SPACE_CAMEL({arguments})",
                    },
                ];
            }

            if (commandName == PascalCommandName)
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = ToPascal(arguments),
                        SubTitle = $"PASCAL({arguments})",
                    },
                    new GeneratedValue
                    {
                        Value = ToPascal(arguments, " "),
                        SubTitle = $"SPACE_PASCAL({arguments})",
                    },
                ];
            }

            if (commandName == SnakeCommandName)
            {
                var snakeCase = ToSnake(arguments);

                return
                [
                    new GeneratedValue { Value = snakeCase, SubTitle = $"SNAKE({arguments})" },
                    new GeneratedValue
                    {
                        Value = snakeCase.ToUpperInvariant(),
                        SubTitle = $"UPPER_SNAKE({arguments})",
                    },
                ];
            }

            if (commandName == KebabCommandName)
            {
                var kebabCase = ToKebab(arguments);

                return
                [
                    new GeneratedValue { Value = kebabCase, SubTitle = $"KEBAB({arguments})" },
                    new GeneratedValue
                    {
                        Value = kebabCase.ToUpperInvariant(),
                        SubTitle = $"UPPER_KEBAB({arguments})",
                    },
                ];
            }

            if (commandName == SpaceCommandName)
            {
                var spaceCase = ToSpace(arguments);

                return
                [
                    new GeneratedValue { Value = spaceCase, SubTitle = $"SPACE({arguments})" },
                    new GeneratedValue
                    {
                        Value = spaceCase.ToLowerInvariant(),
                        SubTitle = $"LOWER_SPACE({arguments})",
                    },
                    new GeneratedValue
                    {
                        Value = spaceCase.ToUpperInvariant(),
                        SubTitle = $"UPPER_SPACE({arguments})",
                    },
                ];
            }

            return null;
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = LowerCommandName,
                    Title = $"{LowerCommandName} - Lowercase a string",
                    SubTitle = $"Example: {LowerCommandName} <your input>",
                },
                new Recommandation
                {
                    SubCommand = UpperCommandName,
                    Title = $"{UpperCommandName} - Uppercase a string",
                    SubTitle = $"Example: {UpperCommandName} <your input>",
                },
                new Recommandation
                {
                    SubCommand = CamelCommandName,
                    Title = $"{CamelCommandName} - Camel case a string",
                    SubTitle = $"Example: {CamelCommandName} <your input>",
                },
                new Recommandation
                {
                    SubCommand = PascalCommandName,
                    Title = $"{PascalCommandName} - Pascal case a string",
                    SubTitle = $"Example: {PascalCommandName} <your input>",
                },
                new Recommandation
                {
                    SubCommand = SnakeCommandName,
                    Title = $"{SnakeCommandName} - Snake case a string",
                    SubTitle = $"Example: {SnakeCommandName} <your input>",
                },
                new Recommandation
                {
                    SubCommand = KebabCommandName,
                    Title = $"{KebabCommandName} - Kebab case a string",
                    SubTitle = $"Example: {KebabCommandName} <your input>",
                },
                new Recommandation
                {
                    SubCommand = SpaceCommandName,
                    Title = $"{SpaceCommandName} - Space a string",
                    SubTitle = $"Example: {SpaceCommandName} <your input>",
                },
            ];
        }

        public static string SplitOnCaps(string input)
        {
            var splits = new List<int>();
            var characters = input.ToCharArray();

            for (var index = 1; index < characters.Length; index++)
            {
                var previousIsLower = !IsUpperCase(characters[index - 1]);
                var nextIsLower =
                    index + 1 >= characters.Length || !IsUpperCase(characters[index + 1]);

                if (IsUpperCase(characters[index]) && (nextIsLower || previousIsLower))
                {
                    splits.Add(index);
                }
            }

            var builder = new StringBuilder();

            var lastSplit = 0;
            foreach (var split in splits)
            {
                builder.Append(input.Substring(lastSplit, split - lastSplit) + " ");
                lastSplit = split;
            }

            builder.Append(input.Substring(lastSplit));

            return builder.ToString();
        }

        public static bool IsUpperCase(char character)
        {
            return char.IsUpper(character);
        }

        [GeneratedRegex(@"[^\p{L}\p{N}]")]
        private static partial Regex OnlyLettersAndNumbersRegex();

        public static string Chunk(string input, Func<string, string> selector, string separator)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            return string.Join(
                separator,
                SplitOnCaps(OnlyLettersAndNumbersRegex().Replace(input, " "))
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(selector)
            );
        }

        public static string ToPascal(string input, string separator = "")
        {
            return Chunk(
                input,
                part => char.ToUpperInvariant(part[0]) + part[1..].ToLowerInvariant(),
                separator
            );
        }

        public static string ToCamel(string input, string separator = "")
        {
            var pascalCase = ToPascal(input, separator);
            if (string.IsNullOrEmpty(pascalCase))
            {
                return string.Empty;
            }

            return char.ToLowerInvariant(pascalCase[0]) + pascalCase[1..];
        }

        public static string ToSnake(string input)
        {
            return Chunk(input, part => part.ToLowerInvariant(), "_");
        }

        public static string ToKebab(string input)
        {
            return Chunk(input, part => part.ToLowerInvariant(), "-");
        }

        public static string ToSpace(string input)
        {
            return Chunk(input, part => part, " ");
        }
    }

    public class UrlDataGenerator : IDataGenerator
    {
        public const string ShortEncodeCommandName = "urle";
        public const string EncodeCommandName = "urlencode";
        public const string ShortDecodeCommandName = "urld";
        public const string DecodeCommandName = "urldecode";

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (string.IsNullOrWhiteSpace(arguments))
            {
                return null;
            }

            if (commandName == EncodeCommandName || commandName == ShortEncodeCommandName)
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = Uri.EscapeDataString(arguments),
                        SubTitle = $"URL_ENCODE({arguments})",
                    },
                ];
            }

            if (commandName == DecodeCommandName || commandName == ShortDecodeCommandName)
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = Uri.UnescapeDataString(arguments),
                        SubTitle = $"URL_DECODE({arguments})",
                    },
                ];
            }

            return null;
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = EncodeCommandName,
                    Title = $"{EncodeCommandName} - URL Encode a string",
                    SubTitle = $"Example: {EncodeCommandName} <your input>",
                },
                new Recommandation
                {
                    SubCommand = DecodeCommandName,
                    Title = $"{DecodeCommandName} - URL Decode a string",
                    SubTitle = $"Example: {DecodeCommandName} <your input>",
                },
            ];
        }
    }

    public class Base64DataGenerator : IDataGenerator
    {
        public const string ShortEncodeCommandName = "base64e";
        public const string EncodeCommandName = "base64encode";
        public const string ShortDecodeCommandName = "base64d";
        public const string DecodeCommandName = "base64decode";

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (string.IsNullOrWhiteSpace(arguments))
            {
                return null;
            }

            if (commandName == EncodeCommandName || commandName == ShortEncodeCommandName)
            {
                var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(arguments));
                var encodedUrlSafe = encoded.TrimEnd('=').Replace('+', '-').Replace('/', '_');

                return
                [
                    new GeneratedValue
                    {
                        Value = encoded,
                        SubTitle = $"BASE64_ENCODE({arguments})",
                    },
                    new GeneratedValue
                    {
                        Value = encodedUrlSafe,
                        SubTitle = $"URL_SAFE_BASE64_ENCODE({arguments})",
                    },
                ];
            }

            if (commandName == DecodeCommandName || commandName == ShortDecodeCommandName)
            {
                arguments = arguments
                    .Replace('-', '+')
                    .Replace('_', '/')
                    .PadRight(arguments.Length + (4 - arguments.Length % 4) % 4, '=');

                var decoded = "(invalid base64 input)";
                try
                {
                    decoded = Encoding.UTF8.GetString(Convert.FromBase64String(arguments));
                }
                catch (FormatException) { }

                return
                [
                    new GeneratedValue
                    {
                        Value = decoded,
                        SubTitle = $"BASE64_DECODE({arguments})",
                    },
                ];
            }

            return null;
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = EncodeCommandName,
                    Title = $"{EncodeCommandName} - Encode a string to Base64",
                    SubTitle = $"Example: {EncodeCommandName} <your input>",
                },
                new Recommandation
                {
                    SubCommand = DecodeCommandName,
                    Title = $"{DecodeCommandName} - Decode a string from Base64",
                    SubTitle = $"Example: {DecodeCommandName} <your input>",
                },
            ];
        }
    }

    public class SlashDataGenerator : IDataGenerator
    {
        public const string SlashCommandName = "slash";

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (string.IsNullOrWhiteSpace(arguments))
            {
                return null;
            }

            if (commandName == SlashCommandName)
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = arguments.Replace("/", "\\"),
                        SubTitle = $"WIN_SLASH({arguments})",
                    },
                    new GeneratedValue
                    {
                        Value = arguments.Replace("\\", "/"),
                        SubTitle = $"UNIX_SLASH({arguments})",
                    },
                ];
            }

            return null;
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = SlashCommandName,
                    Title = $"{SlashCommandName} - Convert slashes to Unix/Windows separator",
                    SubTitle = $"Example: {SlashCommandName} <your input>",
                },
            ];
        }
    }

    public class PatternDataGenerator : IDataGenerator
    {
        public const string PatternCommandName = "pattern";

        public const int DefaultLength = 32;
        public const int MaxLength = 10000;

        public static readonly ImmutableList<PatternMode> Modes = ImmutableList.CreateRange([
            new PatternMode(
                "alpha",
                "abcdefghijklmnopqrstuvwxyz",
                "0123456789",
                "letters a-z, digits 0-9"
            ),
            new PatternMode("hex", "abcdef", "0123456789", "letters a-f, digits 0-9"),
            new PatternMode(
                "base58",
                "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ",
                "123456789",
                "letters without O, I, l, digits 1-9"
            ),
        ]);

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (commandName != PatternCommandName)
            {
                return null;
            }

            var length = DefaultLength;

            if (!string.IsNullOrWhiteSpace(arguments))
            {
                var parts = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (
                    parts.Length > 0
                    && int.TryParse(parts[0], out var parsedLength)
                    && parsedLength > 0
                )
                {
                    length = Math.Min(parsedLength, MaxLength);
                }
            }

            return Modes
                .Select(mode => new GeneratedValue
                {
                    Value = Generate(mode, length),
                    SubTitle = $"PATTERN({length}, {mode.Name.ToLowerInvariant()}): {mode.Description}",
                })
                .ToList();
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = PatternCommandName,
                    Title = $"{PatternCommandName} - Generate a letter/digit pattern",
                    SubTitle = $"Example: {PatternCommandName} [<length>]",
                },
            ];
        }

        private static string Generate(PatternMode mode, int length)
        {
            var builder = new StringBuilder(length);

            for (var index = 0; index < length; index++)
            {
                var step = index / 2;

                builder.Append(
                    index % 2 == 0
                        ? mode.Letters[step % mode.Letters.Length]
                        : mode.Digits[step % mode.Digits.Length]
                );
            }

            return builder.ToString();
        }

        public record PatternMode(string Name, string Letters, string Digits, string Description);
    }

    public class ReverseDataGenerator : IDataGenerator
    {
        public const string ReverseCommandName = "reverse";

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (commandName != ReverseCommandName || string.IsNullOrWhiteSpace(arguments))
            {
                return null;
            }

            // Reverse by text elements so surrogate pairs and combining characters (e.g. emojis, accents) stay intact.
            var elements = new List<string>();
            var enumerator = StringInfo.GetTextElementEnumerator(arguments);
            while (enumerator.MoveNext())
            {
                elements.Add(enumerator.GetTextElement());
            }

            elements.Reverse();

            return
            [
                new GeneratedValue
                {
                    Value = string.Concat(elements),
                    SubTitle = $"REVERSE({arguments})",
                },
            ];
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = ReverseCommandName,
                    Title = $"{ReverseCommandName} - Reverse a string",
                    SubTitle = $"Example: {ReverseCommandName} <your input>",
                },
            ];
        }
    }

    public class ChmodDataGenerator : IDataGenerator
    {
        public const string ChmodCommandName = "chmod";

        private static readonly (string Name, string Short)[] Classes =
        [
            ("User", "u"),
            ("Group", "g"),
            ("Other", "o"),
        ];

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (commandName != ChmodCommandName || string.IsNullOrWhiteSpace(arguments))
            {
                return null;
            }

            var mode = arguments.Trim();
            if (mode.Length != 3 || !mode.All(digit => digit >= '0' && digit <= '7'))
            {
                return
                [
                    new GeneratedValue
                    {
                        Value = $"(invalid mode: {mode})",
                        SubTitle = "Expected 3 octal digits (0-7), e.g. chmod 755",
                    },
                ];
            }

            var permissions = mode.Select(digit => ToPermissions(digit - '0')).ToArray();

            var symbolic = string.Concat(permissions);
            var assignments = string.Join(
                ",",
                Classes.Select((entry, index) => $"{entry.Short}={permissions[index].Replace("-", "")}")
            );

            var values = new List<GeneratedValue>
            {
                new GeneratedValue { Value = symbolic, SubTitle = $"CHMOD({mode}): symbolic" },
                new GeneratedValue { Value = assignments, SubTitle = $"CHMOD({mode}): chmod arguments" },
            };

            for (var index = 0; index < Classes.Length; index++)
            {
                values.Add(
                    new GeneratedValue
                    {
                        Value = permissions[index],
                        Title = $"{Classes[index].Name}: {permissions[index]}",
                        SubTitle = $"{mode[index]} = {Describe(mode[index] - '0')}",
                    }
                );
            }

            return values;
        }

        private static string ToPermissions(int value)
        {
            return string.Concat(
                (value & 4) != 0 ? 'r' : '-',
                (value & 2) != 0 ? 'w' : '-',
                (value & 1) != 0 ? 'x' : '-'
            );
        }

        private static string Describe(int value)
        {
            var names = new List<string>();

            if ((value & 4) != 0)
            {
                names.Add("read");
            }

            if ((value & 2) != 0)
            {
                names.Add("write");
            }

            if ((value & 1) != 0)
            {
                names.Add("execute");
            }

            return names.Count == 0 ? "no permission" : string.Join(", ", names);
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = ChmodCommandName,
                    Title = $"{ChmodCommandName} - Explain a numeric file mode",
                    SubTitle = $"Example: {ChmodCommandName} 755",
                },
            ];
        }
    }

    public class PasswordDataGenerator : IDataGenerator
    {
        public const string PasswordCommandName = "password";

        public const int DefaultLength = 16;
        public const int MaxLength = 1024;

        private const string Letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string Digits = "0123456789";
        private const string Symbols = "!@#$%^&*()-_=+[]{};:,.<>?/~|";

        public static readonly ImmutableList<PasswordVariant> Variants = ImmutableList.CreateRange([
            new PasswordVariant("alpha", Letters + Digits, "letters, digits"),
            new PasswordVariant("alpha+symbols", Letters + Digits + Symbols, "letters, digits, symbols"),
        ]);

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (commandName != PasswordCommandName)
            {
                return null;
            }

            var length = DefaultLength;

            if (!string.IsNullOrWhiteSpace(arguments))
            {
                var parts = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (
                    parts.Length > 0
                    && int.TryParse(parts[0], out var parsedLength)
                    && parsedLength > 0
                )
                {
                    length = Math.Min(parsedLength, MaxLength);
                }
            }

            return Variants
                .Select(variant => new GeneratedValue
                {
                    Value = RandomNumberGenerator.GetString(variant.Characters, length),
                    SubTitle = $"PASSWORD({length}, {variant.Name}): {variant.Description}",
                })
                .ToList();
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = PasswordCommandName,
                    Title = $"{PasswordCommandName} - Generate a random password",
                    SubTitle = $"Example: {PasswordCommandName} [<length>]",
                },
            ];
        }

        public record PasswordVariant(string Name, string Characters, string Description);
    }

    public class NumberDataGenerator : IDataGenerator
    {
        public const string ShortNumberCommandName = "n";
        public const string NumberCommandName = "number";

        public record NumberFormat(string Name, string Prefix, int Base);

        public static readonly NumberFormat Decimal = new("decimal", "", 10);
        public static readonly NumberFormat Hexadecimal = new("hex", "0x", 16);
        public static readonly NumberFormat Octal = new("octal", "0", 8);
        public static readonly NumberFormat Binary = new("binary", "0b", 2);

        public static readonly ImmutableList<NumberFormat> Formats = [Decimal, Hexadecimal, Octal, Binary];

        private const string DigitCharacters = "0123456789abcdef";

        public const int MaxWidth = 1024;

        public List<GeneratedValue> GenerateValues(string commandName, string arguments)
        {
            if (
                (commandName != NumberCommandName && commandName != ShortNumberCommandName)
                || string.IsNullOrWhiteSpace(arguments)
            )
            {
                return null;
            }

            var parts = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var input = parts[0];

            if (parts.Length > 2 || !TryParse(input, out var value, out var inputFormat))
            {
                return Error(
                    $"(invalid number: {arguments.Trim()})",
                    "Expected 0x<hex>, 0b<binary>, 0<octal> or <decimal>, then optionally a width in bits"
                );
            }

            if (parts.Length == 1)
            {
                // The input format goes last, so the conversions show up first.
                return Formats
                    .Where(format => format != inputFormat)
                    .Append(inputFormat)
                    .Select(format => new GeneratedValue
                    {
                        Value = Format(value, format),
                        SubTitle = $"{format.Name.ToUpperInvariant()}({input})",
                    })
                    .ToList();
            }

            if (!int.TryParse(parts[1], out var width) || width <= 0 || width > MaxWidth)
            {
                return Error(
                    $"(invalid width: {parts[1]})",
                    $"Expected a number of bits between 1 and {MaxWidth}, e.g. {ShortNumberCommandName} -1 8"
                );
            }

            return GenerateWithWidth(input, value, inputFormat, width);
        }

        /// <summary>
        /// Treat the value as a fixed-size integer: hex, octal and binary show its two's complement bits,
        /// and the decimal is given both as unsigned and as signed.
        /// </summary>
        private static List<GeneratedValue> GenerateWithWidth(
            string input,
            BigInteger value,
            NumberFormat inputFormat,
            int width
        )
        {
            var modulus = BigInteger.One << width;
            var signedMinimum = -(modulus >> 1);
            var unsignedMaximum = modulus - 1;

            if (value < signedMinimum || value > unsignedMaximum)
            {
                return Error(
                    $"({input} does not fit in {width} bit{(width == 1 ? "" : "s")})",
                    $"Range: {signedMinimum} to {unsignedMaximum}"
                );
            }

            var bits = value.Sign < 0 ? value + modulus : value;
            var signed = bits > (modulus >> 1) - 1 ? bits - modulus : bits;

            var suffix = $"({input}, {width} bit{(width == 1 ? "" : "s")})";

            var unsignedEntry = new GeneratedValue
            {
                Value = Format(bits, Decimal),
                SubTitle = $"UNSIGNED{suffix}",
            };
            var signedEntry = new GeneratedValue
            {
                Value = Format(signed, Decimal),
                SubTitle = $"SIGNED{suffix}",
            };

            var entries = new List<(NumberFormat Format, GeneratedValue Value)>
            {
                (Decimal, unsignedEntry),
                (Decimal, signedEntry),
            };

            foreach (var format in Formats.Where(format => format != Decimal))
            {
                var bitsPerDigit = BitOperations.Log2((uint)format.Base);
                var digitCount = (width + bitsPerDigit - 1) / bitsPerDigit;

                entries.Add(
                    (
                        format,
                        new GeneratedValue
                        {
                            Value = Format(bits, format, digitCount),
                            SubTitle = $"{format.Name.ToUpperInvariant()}{suffix}",
                        }
                    )
                );
            }

            // The input goes last. A negative decimal input was signed, any other decimal input was unsigned.
            var inputEntry =
                inputFormat != Decimal ? entries.First(entry => entry.Format == inputFormat).Value
                : value.Sign < 0 ? signedEntry
                : unsignedEntry;

            return entries
                .Select(entry => entry.Value)
                .Where(entry => entry != inputEntry)
                .Append(inputEntry)
                .ToList();
        }

        private static List<GeneratedValue> Error(string value, string subTitle)
        {
            return [new GeneratedValue { Value = value, SubTitle = subTitle }];
        }

        private static bool TryParse(string input, out BigInteger value, out NumberFormat format)
        {
            value = BigInteger.Zero;

            var negative = input.StartsWith('-');
            var digits = (negative ? input[1..] : input).Replace("_", "").ToLowerInvariant();

            if (digits.StartsWith("0x"))
            {
                format = Hexadecimal;
                digits = digits[2..];
            }
            else if (digits.StartsWith("0b"))
            {
                format = Binary;
                digits = digits[2..];
            }
            else if (digits.StartsWith("0o"))
            {
                format = Octal;
                digits = digits[2..];
            }
            else if (digits.Length > 1 && digits.StartsWith('0'))
            {
                format = Octal;
                digits = digits[1..];
            }
            else
            {
                format = Decimal;
            }

            if (digits.Length == 0)
            {
                return false;
            }

            foreach (var character in digits)
            {
                var digit = DigitCharacters.IndexOf(character);
                if (digit < 0 || digit >= format.Base)
                {
                    return false;
                }

                value = value * format.Base + digit;
            }

            if (negative)
            {
                value = -value;
            }

            return true;
        }

        private static string Format(BigInteger value, NumberFormat format, int minimumDigits = 1)
        {
            var magnitude = BigInteger.Abs(value);

            var builder = new StringBuilder();
            do
            {
                builder.Insert(0, DigitCharacters[(int)(magnitude % format.Base)]);
                magnitude /= format.Base;
            } while (!magnitude.IsZero);

            var digits = builder.ToString().PadLeft(minimumDigits, '0');

            // Octal zero is just "0", not "00".
            var prefix = format == Octal && digits == "0" ? "" : format.Prefix;

            return (value.Sign < 0 ? "-" : "") + prefix + digits;
        }

        public List<Recommandation> Recommand()
        {
            return
            [
                new Recommandation
                {
                    SubCommand = NumberCommandName,
                    Title = $"{NumberCommandName} - Convert a number between decimal, hex, octal and binary",
                    SubTitle = $"Example: {NumberCommandName} 0xff [<bits>]",
                },
            ];
        }
    }
}

using System.ComponentModel;

namespace Starward.Core.Gacha.Arknights;

public readonly record struct EndfieldGachaType(int Value, string? Name = null) : IGachaType
{

    [Description("特许寻访")]
    public const int CharacterSpecial = 101;


    [Description("辉光庆典")]
    public const int CharacterJoint = 102;


    [Description("基础寻访")]
    public const int CharacterStandard = 103;


    [Description("启程寻访")]
    public const int CharacterBeginner = 104;


    [Description("武器寻访")]
    public const int Weapon = 201;


    public const string CharacterSpecialPoolType = "E_CharacterGachaPoolType_Special";

    public const string CharacterJointPoolType = "E_CharacterGachaPoolType_Joint";

    public const string CharacterStandardPoolType = "E_CharacterGachaPoolType_Standard";

    public const string CharacterBeginnerPoolType = "E_CharacterGachaPoolType_Beginner";


    public string ToLocalization()
    {
        if (!string.IsNullOrWhiteSpace(Name))
        {
            return Name;
        }
        return Value switch
        {
            CharacterSpecial => "特许寻访",
            CharacterJoint => "辉光庆典",
            CharacterStandard => "基础寻访",
            CharacterBeginner => "启程寻访",
            Weapon => "武器寻访",
            _ => $"寻访 {Value}",
        };
    }


    public override string ToString() => Value.ToString();

    public static implicit operator EndfieldGachaType(int value) => new(value);

    public static implicit operator int(EndfieldGachaType value) => value.Value;


    public static EndfieldGachaType FromCharacterPoolType(string poolType)
    {
        return poolType switch
        {
            CharacterSpecialPoolType => new(CharacterSpecial),
            CharacterJointPoolType => new(CharacterJoint),
            CharacterStandardPoolType => new(CharacterStandard),
            CharacterBeginnerPoolType => new(CharacterBeginner),
            _ => new(CharacterSpecial, poolType),
        };
    }


    public static IReadOnlyCollection<IGachaType> QueryTypes { get; } = new EndfieldGachaType[]
    {
        new(CharacterSpecial),
        new(CharacterJoint),
        new(CharacterStandard),
        new(CharacterBeginner),
        new(Weapon),
    }.Cast<IGachaType>().ToList().AsReadOnly();


    public static IReadOnlyList<string> CharacterPoolTypes { get; } =
    [
        CharacterSpecialPoolType,
        CharacterJointPoolType,
        CharacterStandardPoolType,
        CharacterBeginnerPoolType,
    ];

}

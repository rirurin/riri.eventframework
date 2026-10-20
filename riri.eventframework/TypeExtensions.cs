// using UE.Toolkit.Core.Types.Unreal.UE5_4_4;
// using FName = UE.Toolkit.Core.Types.Unreal.UE5_4_4.FName;

using UE.Toolkit.P3RTypes;

namespace riri.eventframework;

/*
public static class TypeExtensions
{
    public static FName FromNT(this p3rpc.nativetypes.Interfaces.FName name)
        => new()
        {
            ComparisonIndex = new FNameEntryId { Value = name.pool_location },
            Number = new FNameEntryId { Value = name.field04 }
        };

    public static p3rpc.nativetypes.Interfaces.FName ToNT(this FName name)
        => new()
        {
            pool_location = name.ComparisonIndex.Value,
            field04 = name.Number.Value
        };
}
*/

public static class UAtlEvtSubsystemExtensions
{
    // FUN_141097f20 (originally from p3rpc.nativetypes: https://github.com/rirurin/p3rpc.nativetypes/blob/master/p3rpc.nativetypes.Interfaces/Xrd777.cs#L4787)
    public static uint GetEvtPreDataHash(EAtlEvtEventCategoryType category, uint major, uint minor)
    {
        uint uVar3 = major - minor ^ (uint)minor >> 0xd;
        uint uVar1 = (uint)(-0x61c88647 - uVar3) - minor ^ uVar3 << 8;
        uint uVar4 = (minor - uVar1) - uVar3 ^ uVar1 >> 0xd;
        uVar3 = (uVar3 - uVar1) - uVar4 ^ uVar4 >> 0xc;
        uVar1 = (uVar1 - uVar3) - uVar4 ^ uVar3 << 0x10;
        uVar4 = (uVar4 - uVar1) - uVar3 ^ uVar1 >> 5;
        uVar3 = (uVar3 - uVar1) - uVar4 ^ uVar4 >> 3;
        uVar1 = (uVar1 - uVar3) - uVar4 ^ uVar3 << 10;
        uVar1 = (uVar4 - uVar1) - uVar3 ^ uVar1 >> 0xf;
        uint iVar2 = uVar1 - (uint)category;
        uVar3 = 0x9e3779b9 - uVar1 ^ iVar2 * 0x100;
        uVar4 = ((uint)category - uVar3) - iVar2 ^ uVar3 >> 0xd;
        uVar1 = (iVar2 - uVar3) - uVar4 ^ uVar4 >> 0xc;
        uVar3 = (uVar3 - uVar1) - uVar4 ^ uVar1 << 0x10;
        uVar4 = (uVar4 - uVar3) - uVar1 ^ uVar3 >> 5;
        uVar1 = (uVar1 - uVar3) - uVar4 ^ uVar4 >> 3;
        uVar3 = (uVar3 - uVar1) - uVar4 ^ uVar1 << 10;
        return (uVar4 - uVar3) - uVar1 ^ uVar3 >> 0xf;
    }
}
// =============================================================================
// BF1LocalizationTool.Core — Bf2Widescreen/CreditsCenterPatchBuilder.cs
// Автор / Author: EMP_UA (https://github.com/EMP-UA)
// Ліцензія / License: MIT
// =============================================================================
// UA: Центрування кінцевих титрів (`ifs_credits`, shell.lvl).
//
//     Скрипт екрана (`fnBuildScreen`, прототип №12 серед вкладених) задає
//     ліву межу прямокутника рядків титрів:
//         pc0-1   R1, R2, R3, R4 := ScriptCB_GetScreenInfo()   (W, H, v, widescreen)
//         pc17    R7 := R1 * R4                                (W * widescreen)
//         pc18    R7 := R7 - R5                                (R5 = textw = safeW * 0.62)
//         pc19    R7 := R7 * 0.5
//         pc20    this.fTextX := R7
//     тобто fTextX = (W * widescreen - textw) / 2. Рядки мають halign=hcenter
//     у прямокутнику шириною textw, тож центр рядка = W * widescreen / 2.
//     Контейнер рядків `Lines` повернутий навколо осі X (rotX = 40, zpos = 210),
//     тому рядки відмальовуються в перспективі з точкою сходу на центрі екрана.
//
//     `widescreen` (4-те значення ScriptCB_GetScreenInfo) на 1920×1080
//     дорівнює 4/3 (BF2_MOVIE_SUBTITLES_INVESTIGATION.md), на 4:3 — 1.0.
//     Центр прямокутника: 1280 px замість 960 px на 1920×1080 (виконання
//     скрипта у власній VM: fTextX = 744.32, textw = 1071.36 -> центр 1280.0).
//
//     Виміряно на знімках гри 1920×1080 (`20261010133800_1.jpg`,
//     `Знімок екрана 2026-11-02 110838.png`): центри рядків лежать на прямій
//     x ≈ 1278 + 0.222·y, тобто праворуч від центру екрана на 320 px × масштаб
//     перспективи; рядок "Developed by Pandemic Studios in association with
//     LucasArts" на другому знімку обрізаний правим краєм екрана.
//
//     Патч: pc17 `MUL R7 R1 R4` -> `MOVE R7 R1`. fTextX = (W - textw) / 2,
//     центр прямокутника = W / 2 за будь-якого співвідношення сторін; на 4:3
//     (widescreen = 1.0) результат не змінюється. Розмір BODY-чанка й файлу
//     не змінюється; змінюється одне слово інструкції.
//
//     Перевірено в грі на 1920×1080 (`20261209020439_1.jpg`): рядки по центру
//     екрана, сходяться до точки сходу симетрично, найширший рядок уміщається.
//
// EN: Centring of the end credits (`ifs_credits`, shell.lvl).
//
//     The screen script (`fnBuildScreen`, nested prototype no. 12) sets the
//     left edge of the credit-line rectangle:
//         pc0-1   R1, R2, R3, R4 := ScriptCB_GetScreenInfo()   (W, H, v, widescreen)
//         pc17    R7 := R1 * R4                                (W * widescreen)
//         pc18    R7 := R7 - R5                                (R5 = textw = safeW * 0.62)
//         pc19    R7 := R7 * 0.5
//         pc20    this.fTextX := R7
//     that is, fTextX = (W * widescreen - textw) / 2. The lines use
//     halign=hcenter inside a rectangle textw wide, so the line centre =
//     W * widescreen / 2. The `Lines` container is rotated around the X axis
//     (rotX = 40, zpos = 210), so the lines are drawn in perspective with the
//     vanishing point at the screen centre.
//
//     `widescreen` (the 4th value of ScriptCB_GetScreenInfo) is 4/3 at
//     1920×1080 (BF2_MOVIE_SUBTITLES_INVESTIGATION.md) and 1.0 at 4:3. The
//     rectangle centre: 1280 px instead of 960 px at 1920×1080 (running the
//     script in an own VM: fTextX = 744.32, textw = 1071.36 -> centre 1280.0).
//
//     Measured on 1920×1080 in-game screenshots (`20261010133800_1.jpg`,
//     `Знімок екрана 2026-11-02 110838.png`): the line centres lie on the
//     straight line x ≈ 1278 + 0.222·y, i.e. right of the screen centre by
//     320 px × the perspective scale; the line "Developed by Pandemic
//     Studios in association with LucasArts" is clipped by the right screen
//     edge on the second screenshot.
//
//     The patch: pc17 `MUL R7 R1 R4` -> `MOVE R7 R1`. fTextX = (W - textw) / 2,
//     the rectangle centre = W / 2 at any aspect ratio; at 4:3
//     (widescreen = 1.0) the result is unchanged. The BODY chunk's and the
//     file's size are unchanged; one instruction word changes.
//
//     Verified in-game at 1920×1080 (`20261209020439_1.jpg`): the lines are
//     centred on the screen, converge symmetrically to the vanishing point,
//     and the widest line fits.
// =============================================================================

using BF1LocalizationTool.Core.Chunks;
using BF1LocalizationTool.Core.Scripts;

namespace BF1LocalizationTool.Core.Bf2Widescreen;

public static class CreditsCenterPatchBuilder
{
    // UA: Ім'я екрана (scr_/NAME) у shell.lvl.
    // EN: The screen's name (scr_/NAME) in shell.lvl.
    public const string ScreenName = "ifs_credits";

    // UA: pc виклику ScriptCB_GetScreenInfo та інструкції множення W * widescreen.
    // EN: pc of the ScriptCB_GetScreenInfo call and of the W * widescreen multiplication.
    public const int GetScreenInfoGlobalPc = 0;
    public const int GetScreenInfoCallPc = 1;
    public const int MultiplyPc = 17;
    public const int SubtractPc = 18;
    public const int HalvePc = 19;
    public const int StoreTextXPc = 20;

    public const int RegisterWidth = 1;        // R1 — W
    public const int RegisterWidescreen = 4;   // R4 — widescreen
    public const int RegisterResult = 7;       // R7 — W * widescreen
    public const int RegisterTextWidth = 5;    // R5 — textw

    public sealed record Plan(
        string Label,
        int BodyOffset,
        byte[] OldBytes,
        byte[] NewBytes,
        string PrototypePath);

    // -------------------------------------------------------------------------
    // UA: Знаходить `ifs_credits`, розбирає BODY, перевіряє pc0-1 і pc17-20
    //     (опкоди, регістри, константи) і повертає план. Кидає виняток на
    //     будь-яку невідповідність.
    // EN: Finds `ifs_credits`, parses the BODY, verifies pc0-1 and pc17-20
    //     (opcodes, registers, constants) and returns the plan. Throws on
    //     any mismatch.
    // -------------------------------------------------------------------------
    public static Plan BuildPlan(UcfbChunk shellLvlRoot)
    {
        var script = FindScript(shellLvlRoot);
        var parsed = Lua50BytecodeReader.Parse(script.BodyChunk.RawData);
        var proto = LocateBuildScreenPrototype(parsed.Root);

        var getGlobal = RequirePc(proto, GetScreenInfoGlobalPc);
        if (getGlobal.Opcode != LuaOpcode.GetGlobal || getGlobal.Bx is null ||
            !IsString(proto, getGlobal.Bx.Value, "ScriptCB_GetScreenInfo"))
            throw Mismatch(proto, getGlobal, "GETGLOBAL ScriptCB_GetScreenInfo");

        // UA: CALL A=1 B=1 C=5 — 0 аргументів, 4 результати у R1..R4.
        // EN: CALL A=1 B=1 C=5 — 0 arguments, 4 results into R1..R4.
        var call = RequirePc(proto, GetScreenInfoCallPc);
        if (call.Opcode != LuaOpcode.Call || call.A != RegisterWidth || call.B != 1 || call.C != 5)
            throw Mismatch(proto, call, $"CALL A={RegisterWidth} B=1 C=5");

        var multiply = RequirePc(proto, MultiplyPc);
        RequireWordOffset(multiply);
        if (multiply.Opcode != LuaOpcode.Mul || multiply.A != RegisterResult ||
            multiply.B != RegisterWidth || multiply.C != RegisterWidescreen)
            throw Mismatch(proto, multiply,
                $"MUL A={RegisterResult} B={RegisterWidth} C={RegisterWidescreen} (вихідний файл / the original file)");

        var subtract = RequirePc(proto, SubtractPc);
        if (subtract.Opcode != LuaOpcode.Sub || subtract.A != RegisterResult ||
            subtract.B != RegisterResult || subtract.C != RegisterTextWidth)
            throw Mismatch(proto, subtract, $"SUB A={RegisterResult} B={RegisterResult} C={RegisterTextWidth}");

        // UA: pc19 — множення на 0.5 (RK-константа в C).
        // EN: pc19 — multiplication by 0.5 (an RK constant in C).
        var halve = RequirePc(proto, HalvePc);
        if (halve.Opcode != LuaOpcode.Mul || halve.A != RegisterResult || halve.B != RegisterResult ||
            halve.C is null || halve.C < 128 || !IsNumber(proto, halve.C.Value - 128, 0.5f))
            throw Mismatch(proto, halve, $"MUL A={RegisterResult} B={RegisterResult} C=<0.5>");

        // UA: pc20 — this.fTextX := R7 (SETTABLE A=0, B=<"fTextX">, C=R7).
        // EN: pc20 — this.fTextX := R7 (SETTABLE A=0, B=<"fTextX">, C=R7).
        var store = RequirePc(proto, StoreTextXPc);
        if (store.Opcode != LuaOpcode.SetTable || store.A != 0 || store.C != RegisterResult ||
            store.B is null || store.B < 128 || !IsString(proto, store.B.Value - 128, "fTextX"))
            throw Mismatch(proto, store, $"SETTABLE A=0 B=<\"fTextX\"> C={RegisterResult}");

        return new Plan(
            $"{proto.Path} pc={MultiplyPc}",
            multiply.WordOffset,
            EncodeAbc(LuaOpcode.Mul, RegisterResult, RegisterWidth, RegisterWidescreen),
            EncodeAbc(LuaOpcode.Move, RegisterResult, RegisterWidth, 0),
            proto.Path);
    }

    // -------------------------------------------------------------------------
    // UA: Застосовує план НА МІСЦІ до BODY-чанка `ifs_credits` у дереві
    //     `shellLvlRoot` (масив RawData змінюється; розмір чанка той самий).
    //     Перед записом звіряє СТАРІ 4 байти за зміщенням.
    // EN: Applies the plan IN PLACE to the `ifs_credits` BODY chunk inside
    //     the `shellLvlRoot` tree (the RawData array is modified; the chunk
    //     size is unchanged). Checks the OLD 4 bytes at the offset first.
    // -------------------------------------------------------------------------
    public static void Apply(UcfbChunk shellLvlRoot, Plan plan)
    {
        var data = FindScript(shellLvlRoot).BodyChunk.RawData;

        if (plan.BodyOffset < 0 || plan.BodyOffset + plan.OldBytes.Length > data.Length)
            throw new InvalidDataException(
                $"UA: {plan.Label}: зміщення {plan.BodyOffset} (довжина {plan.OldBytes.Length}) поза BODY " +
                $"(розмір {data.Length}). / " +
                $"EN: {plan.Label}: the offset {plan.BodyOffset} (length {plan.OldBytes.Length}) is outside " +
                $"the BODY (size {data.Length}).");

        for (var i = 0; i < plan.OldBytes.Length; i++)
        {
            if (data[plan.BodyOffset + i] != plan.OldBytes[i])
                throw new InvalidDataException(
                    $"UA: {plan.Label}: за зміщенням {plan.BodyOffset + i} очікувався байт " +
                    $"0x{plan.OldBytes[i]:X2}, а лежить 0x{data[plan.BodyOffset + i]:X2}. / " +
                    $"EN: {plan.Label}: at offset {plan.BodyOffset + i} expected byte " +
                    $"0x{plan.OldBytes[i]:X2}, found 0x{data[plan.BodyOffset + i]:X2}.");
        }

        Array.Copy(plan.NewBytes, 0, data, plan.BodyOffset, plan.NewBytes.Length);
    }

    // -------------------------------------------------------------------------
    // UA: Перевірка ПІСЛЯ запису: заново розбирає BODY й повертає опкод
    //     інструкції на pc17 (очікується Move).
    // EN: POST-write verification: re-parses the BODY and returns the opcode
    //     of the instruction at pc17 (Move expected).
    // -------------------------------------------------------------------------
    public static LuaOpcode ReadCurrentOpcode(UcfbChunk shellLvlRoot)
    {
        var script = FindScript(shellLvlRoot);
        var parsed = Lua50BytecodeReader.Parse(script.BodyChunk.RawData);
        var proto = LocateBuildScreenPrototype(parsed.Root);
        var instruction = RequirePc(proto, MultiplyPc);
        if (instruction.A != RegisterResult || instruction.B != RegisterWidth)
            throw Mismatch(proto, instruction, $"A={RegisterResult} B={RegisterWidth}");
        return instruction.Opcode;
    }

    private static ScriptResource FindScript(UcfbChunk shellLvlRoot)
    {
        var script = ScriptChunkLocator.FindAll(shellLvlRoot)
            .FirstOrDefault(s => s.Name == ScreenName);
        if (script is null)
            throw new InvalidDataException(
                $"UA: Екран '{ScreenName}' не знайдено серед scr_-ресурсів shell.lvl. / " +
                $"EN: Screen '{ScreenName}' was not found among shell.lvl's scr_ resources.");
        return script;
    }

    // UA: Знаходить прототип `fnBuildScreen` не за голим індексом, а за
    //     вмістом його пулу констант — усі рядки-маркери мають бути
    //     присутні, і такий прототип має бути рівно один.
    // EN: Finds the `fnBuildScreen` prototype not by a bare index but by its
    //     constant pool's content — every marker string must be present, and
    //     there must be exactly one such prototype.
    private static LuaFunctionPrototype LocateBuildScreenPrototype(LuaFunctionPrototype root)
    {
        string[] required = ["fTextX", "fScreenB", "iMaxLines", "NewIFText", "Helptext_Back"];

        bool HasAllMarkers(LuaFunctionPrototype proto)
        {
            var strings = proto.Constants
                .Where(k => k.Kind == LuaConstantKind.String)
                .Select(k => k.StringValue)
                .ToHashSet(StringComparer.Ordinal);
            return required.All(strings.Contains);
        }

        var candidates = root.NestedPrototypes.Where(HasAllMarkers).ToList();
        if (candidates.Count != 1)
            throw new InvalidDataException(
                $"UA: '{ScreenName}': знайдено {candidates.Count} вкладених прототипів із маркерними " +
                $"рядками ({string.Join(", ", required)}), очікувався рівно 1. / " +
                $"EN: '{ScreenName}': found {candidates.Count} nested prototypes with the marker strings " +
                $"({string.Join(", ", required)}), expected exactly 1.");

        return candidates[0];
    }

    private static bool IsString(LuaFunctionPrototype proto, int index, string value)
    {
        if (index < 0 || index >= proto.Constants.Count)
            return false;
        var constant = proto.Constants[index];
        return constant.Kind == LuaConstantKind.String && constant.StringValue == value;
    }

    private static bool IsNumber(LuaFunctionPrototype proto, int index, float value)
    {
        if (index < 0 || index >= proto.Constants.Count)
            return false;
        var constant = proto.Constants[index];
        return constant.Kind == LuaConstantKind.Number && constant.NumberValue == value;
    }

    private static LuaInstruction RequirePc(LuaFunctionPrototype proto, int pc)
    {
        var instruction = proto.Instructions.FirstOrDefault(ins => ins.Pc == pc);
        if (instruction is null)
            throw new InvalidDataException(
                $"UA: '{ScreenName}'/{proto.Path}: інструкції з pc={pc} не існує. / " +
                $"EN: '{ScreenName}'/{proto.Path}: no instruction with pc={pc} exists.");
        return instruction;
    }

    private static void RequireWordOffset(LuaInstruction instruction)
    {
        if (instruction.WordOffset < 0)
            throw new InvalidDataException(
                "UA: інструкція без дійсного зміщення (WordOffset<0) — внутрішня помилка парсера. / " +
                "EN: an instruction with no valid offset (WordOffset<0) — a parser-internal error.");
    }

    private static InvalidDataException Mismatch(LuaFunctionPrototype proto, LuaInstruction instruction,
        string expected) =>
        new(
            $"UA: '{ScreenName}'/{proto.Path} pc={instruction.Pc}: очікувалось {expected}, знайдено " +
            $"{instruction.Opcode} A={instruction.A} B={instruction.B} C={instruction.C} Bx={instruction.Bx}. " +
            "Файл відрізняється від проаналізованого — патч НЕ застосовується. / " +
            $"EN: '{ScreenName}'/{proto.Path} pc={instruction.Pc}: expected {expected}, found " +
            $"{instruction.Opcode} A={instruction.A} B={instruction.B} C={instruction.C} Bx={instruction.Bx}. " +
            "The file differs from the one analyzed — the patch is NOT applied.");

    // UA: Кодує iABC-слово за тим самим бітовим розкладом, що й
    //     Lua50BytecodeReader.DecodeInstruction (опкод у бітах 0-5, C у бітах
    //     6-14, B у бітах 15-23, A у бітах 24-31).
    // EN: Encodes an iABC word using the same bit layout as
    //     Lua50BytecodeReader.DecodeInstruction (opcode in bits 0-5, C in
    //     bits 6-14, B in bits 15-23, A in bits 24-31).
    private static byte[] EncodeAbc(LuaOpcode opcode, int a, int b, int c)
    {
        var word = ((uint)a << 24) | ((uint)b << 15) | ((uint)c << 6) | (uint)opcode;
        return BitConverter.GetBytes(word);
    }
}

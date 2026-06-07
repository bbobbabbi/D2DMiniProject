// 철권식 숫자 방향 표기입니다. 실제 입력은 키보드 방향키로 받습니다.
// 4는 왼쪽, 2는 아래, 6은 오른쪽, 8은 위쪽입니다.
public enum BeatSkillInput
{
    Left = 4,
    Down = 2,
    Right = 6,
    Up = 8,
}

// 스킬 하나의 이름과 입력 커맨드를 담습니다.
public sealed class BeatSkillDefinition
{
    public readonly string Id;
    public readonly string Title;
    public readonly BeatSkillInput[] Sequence;

    public BeatSkillDefinition(string id, string title, BeatSkillInput[] sequence)
    {
        Id = id;
        Title = title;
        Sequence = sequence;
    }
}

// 스킬 목록입니다. 새 스킬은 여기에 커맨드를 추가한 뒤 컨트롤러에서 실행 효과만 연결하면 됩니다.
public static class BeatSkillCatalog
{
    public static readonly BeatSkillDefinition ClearEnemies = new BeatSkillDefinition(
        "clear_enemies",
        "Clear Enemies",
        new[] { BeatSkillInput.Left, BeatSkillInput.Down, BeatSkillInput.Right });

    public static readonly BeatSkillDefinition[] All =
    {
        ClearEnemies,
    };

    public static BeatSkillDefinition FindExact(BeatSkillInput[] buffer, int count)
    {
        for (int i = 0; i < All.Length; i++)
        {
            BeatSkillDefinition skill = All[i];
            if (skill.Sequence.Length != count)
            {
                continue;
            }

            bool match = true;
            for (int step = 0; step < count; step++)
            {
                if (skill.Sequence[step] != buffer[step])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                return skill;
            }
        }

        return null;
    }

    public static bool HasPrefix(BeatSkillInput[] buffer, int count)
    {
        for (int i = 0; i < All.Length; i++)
        {
            BeatSkillDefinition skill = All[i];
            if (skill.Sequence.Length < count)
            {
                continue;
            }

            bool match = true;
            for (int step = 0; step < count; step++)
            {
                if (skill.Sequence[step] != buffer[step])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                return true;
            }
        }

        return false;
    }
}

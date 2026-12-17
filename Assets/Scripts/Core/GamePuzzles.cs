using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Game
{
    struct WordSpec
    {
        public string answer;
        public string[] accepts;
        public string[] clues;
    }

    static readonly WordSpec[] PfWords =
    {
        new WordSpec
        {
            answer = "АБЫЛАЙ ХАН",
            accepts = new[] { "АБЫЛАЙХАН", "АБЫЛАЙ", "ABYLAIKHAN", "ABYLAI", "ABYLAYKHAN", "ABYLAY" },
            clues = new[]
            {
                "Вопрос 1: Кто был ханом Среднего жуза, настоящее имя которого — Абильмансур?",
                "Вопрос 2: Чьё имя стало боевым кличем казахов в борьбе против джунгар?",
                "Вопрос 3: Чьё имя носят улица в Алматы и Университет международных отношений и мировых языков?"
            }
        },
        new WordSpec
        {
            answer = "КАЗЫБЕК БИ",
            accepts = new[] { "КАЗЫБЕКБИ", "КАЗЫБЕК", "KAZYBEKBI", "KAZYBEK" },
            clues = new[]
            {
                "Вопрос 1: Кто из трёх великих биев представлял Средний жуз?",
                "Вопрос 2: Кто из великих биев родился в 1667 году?",
                "Вопрос 3: Чьё имя носит улица в Алматы, пересекающая улицу Толе би?"
            }
        },
        new WordSpec
        {
            answer = "ПАНФИЛОВ",
            accepts = new[] { "ПАНФИЛОВ", "PANFILOV" },
            clues = new[]
            {
                "Вопрос 1: Фамилия генерал-майора, командовавшего 316-й стрелковой дивизией, сформированной в Алма-Ате?",
                "Вопрос 2: Какой генерал погиб под Москвой в 1941 году, командуя дивизией «28 героев»?",
                "Вопрос 3: Чьё имя носят улица в Алматы и парк с мемориалом «28 гвардейцам»?"
            }
        },
        new WordSpec
        {
            answer = "ТОЛЕ БИ",
            accepts = new[] { "ТОЛЕБИ", "TOLEBI" },
            clues = new[]
            {
                "Вопрос 1: Кто из трёх великих биев представлял Старший жуз?",
                "Вопрос 2: Кто из великих биев родился в 1663 году?",
                "Вопрос 3: Чьё имя носит улица, на которой находится главный корпус КБТУ?"
            }
        }
    };

    static readonly WordSpec FinalWord = new WordSpec
    {
        answer = "КБТУ",
        accepts = new[] { "КБТУ", "KBTU" },
        clues = new[]
        {
            "Вопрос 1: Как сокращённо называется Казахстанско-Британский технический университет?",
            "Вопрос 2: Какой университет Алматы находится по адресу улица Толе би, 59?",
            "Вопрос 3: В каком университете есть факультет SITE (School of Information Technology and Engineering)?"
        }
    };

    static string CleanAnswer(string text)
    {
        if (text == null) return "";
        string result = text.Trim().ToUpperInvariant();
        result = result.Replace(" ", "");
        result = result.Replace("-", "");
        result = result.Replace("Ё", "Е");
        return result;
    }

    void SeqPress(int color)
    {
        if (seqDone) return;
        if (ps.seq[seqProg] == color)
        {
            seqProg++;
            Sfx.PlayLever();
            Msg($"Щёлк! Рычаг {seqProg}/{ps.seq.Length}", 1.5f);
        }
        else
        {
            seqProg = 0;
            Sfx.PlayError();
            Msg("Неверный цвет блока! Последовательность сброшена.", 2.5f);
        }
        if (seqProg >= ps.seq.Length)
        {
            seqDone = true;
            Sfx.PlayUnlock();
            Msg("Рычаги активированы!", 3f);
            CheckComplete();
        }
    }

    void SubmitWord()
    {
        string guess = CleanAnswer(wordInput);
        bool match = false;
        if (ps.wordAccepts != null)
        {
            foreach (string accept in ps.wordAccepts)
            {
                if (guess == CleanAnswer(accept))
                {
                    match = true;
                    break;
                }
            }
        }
        if (match)
        {
            wordDone = true;
            state = GState.Play;
            Sfx.PlayUnlock();
            Msg($"Терминал принял пароль «{ps.wordAnswer}»!", 3.5f);
            CheckComplete();
        }
        else
        {
            Sfx.PlayError();
            wordErr = "Неверный ответ. Прочитай вопросы на записках в комнате!";
            wordInput = "";
        }
    }

    void TurnDial(int delta)
    {
        safeDial = (safeDial + delta + 60) % 60;
        Sfx.PlayClick();
        safeErr = "";
    }

    void TestDial()
    {
        if (safeStep >= ps.safeTargets.Length) return;
        if (safeDial == ps.safeTargets[safeStep])
        {
            Sfx.PlayUnlock();
            safeStep++;
            safeErr = $"Щелчок! Деление {safeStep}/3 поймано.";
            if (safeStep >= ps.safeTargets.Length)
            {
                safeDone = true;
                state = GState.Play;
                Msg("Сейф открылся!", 3.5f);
                CheckComplete();
            }
        }
        else
        {
            Sfx.PlayError();
            safeStep = 0;
            safeErr = "Сорвалось! Сейф сброшен на шаг 1/3.";
        }
    }

    void CheckComplete()
    {
        if (def.needKeyCard && !cardDone) return;
        if (def.needWord && !wordDone) return;
        if (def.needSafe && !safeDone) return;
        if (def.needFuses && !fusesDone) return;
        if (def.needCrates && !cratesDone) return;
        if (def.seqLen > 0 && !seqDone) return;
        if (ps == null || ps.done) return;

        ps.done = true;
        int n = def.puzzle;
        completed = Mathf.Max(completed, n);
        player.PlayClip(AnimClip.Victory, 1.8f);
        Sfx.PlayUnlock();

        switch (n)
        {
            case 1: hasW[1] = true; ammo += 12; cur = 1; break;
            case 2: heal = true; medkits += 2; break;
            case 3: hasW[2] = true; ammo += 8; cur = 2; break;
            case 4: dash = true; break;
            case 5: hasW[3] = true; ammo += 30; cur = 3; break;
            case 6: armor = true; break;
            case 7: grenades += 4; ammo += 10; break;
        }
        Msg($"ЭТАП {n}/7 ПРОЙДЕН!\nНаграда: {Rewards[n]}\nВраги стали сильнее: урон x{EnemyDamageMultiplier():0.00}", 7f);
        SaveGame();
    }

    public void UseMedkit()
    {
        if (!heal) { Sfx.PlayError(); Msg("Навык лечения откроется после этапа 2.", 2f); return; }
        if (medkits <= 0) { Sfx.PlayError(); Msg("Нет аптечек.", 1.5f); return; }
        if (hp >= maxHp) return;
        medkits--;
        hp = Mathf.Min(maxHp, hp + 40f);
        Sfx.PlayPickup();
        Msg("+40 HP", 1.5f);
    }
}

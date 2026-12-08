namespace EdoMuseum
{
    internal static class MuseumCatalog
    {
        internal enum Form { Print, TeaBowl, IncenseBurner }

        internal sealed class Exhibit
        {
            internal readonly string Image, Title, Credit, Description;
            internal readonly Form Display;
            internal readonly int CollectionSlot;

            internal Exhibit(string image, string title, string credit, string description, Form display, int collectionSlot = -1)
            {
                Image = image;
                Title = title;
                Credit = credit;
                Description = description;
                Display = display;
                CollectionSlot = collectionSlot;
            }
        }

        internal static readonly Exhibit[] Exhibits =
        {
            new Exhibit("wave", "Большая волна", "Кацусика Хокусай · около 1830–1832",
                "Гребень навис над лодками. Маленький треугольник за волной — гора Фудзи. " +
                "Хокусай печатал рисунок с деревянных досок и использовал насыщенный берлинский синий.",
                Form.Print, 0),
            new Exhibit("fuji", "Красная Фудзи", "Кацусика Хокусай · около 1830–1832",
                "На рассвете гора может казаться красной. У подножия видны крошечные деревья, " +
                "а на вершине лежит снег. Сравни размер Фудзи здесь и на «Большой волне».", Form.Print),
            new Exhibit("plum", "Сливовый сад в Камата", "Утагава Хиросигэ · 1857",
                "Яркие ветви сливы и дорожки ведут взгляд вглубь сада. " +
                "Работа входит в серию «Сто знаменитых видов Эдо». Эдо — прежнее название Токио.",
                Form.Print, 1),
            new Exhibit("snow", "Утро после снегопада", "Кацусика Хокусай · около 1830–1832",
                "Люди смотрят со смотровой площадки на заснеженный пейзаж. " +
                "Белые участки бумаги помогают передать снег и зимний свет.", Form.Print),
            new Exhibit("bowl", "Чайная чаша раку", "Раку Тёню · около 1750",
                "В этой чаше готовили и пили чай во время чайной церемонии. " +
                "Чёрная глазурь покрывает глину только частично. Осмотри край, стенки и небольшую ножку.",
                Form.TeaBowl, 2),
            new Exhibit("incense", "Курильница сацума", "Япония · около 1800",
                "Внутри сжигали благовония. Дым выходил через отверстия в крышке. " +
                "Глину покрыли светлой глазурью с мелкими трещинками и украсили цветными эмалями и золотом.",
                Form.IncenseBurner, 3)
        };

        internal sealed class Question
        {
            internal readonly string Prompt, Explanation;
            internal readonly string[] Answers;
            internal readonly int Correct;

            internal Question(string prompt, string[] answers, int correct, string explanation)
            {
                Prompt = prompt;
                Answers = answers;
                Correct = correct;
                Explanation = explanation;
            }
        }

        internal static readonly Question[] Questions =
        {
            new Question("Какая гора видна за Большой волной?",
                new[] { "Фудзи", "Эверест", "Эльбрус" }, 0,
                "За волной художник изобразил Фудзи."),
            new Question("Для чего использовали чашу раку?",
                new[] { "Хранили кисти", "Готовили и пили чай", "Сжигали благовония" }, 1,
                "Чаша раку — предмет чайной церемонии."),
            new Question("Зачем в крышке курильницы отверстия?",
                new[] { "Чтобы легче было рисовать узор", "Чтобы вставить ручку", "Чтобы выпустить дым" }, 2,
                "Через отверстия выходил ароматный дым.")
        };
    }
}

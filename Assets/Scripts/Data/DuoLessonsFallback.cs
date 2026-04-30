using System;
using UnityEngine;

public static class DuoLessonsFallback
{
    public static LessonsJsonRoot Create()
    {
        return new LessonsJsonRoot
        {
            lessons = new[]
            {
                new LessonEntry
                {
                    slug = "en-basico-1",
                    title = "Inglês básico 1",
                    subtitle = "Saudações e essenciais",
                    icon = "🇬🇧",
                    questions = new[]
                    {
                        Q("translate", "Traduza para o português:", "Hello",
                            new[] { "Olá", "Adeus", "Obrigado", "Por favor" }, 0),
                        Q("translate", "Traduza para o inglês:", "Obrigado",
                            new[] { "Thanks", "Please", "Sorry", "Welcome" }, 0),
                        Q("listen", "Escolha a palavra em inglês para:", "água",
                            new[] { "water", "fire", "bread", "milk" }, 0),
                        Q("translate", "Complete a frase:", "Good ___",
                            new[] { "morning", "night", "bye", "hi" }, 0),
                        Q("translate", "Traduza para o inglês:", "Por favor",
                            new[] { "Please", "Thanks", "Hello", "Sorry" }, 0),
                    }
                },
                new LessonEntry
                {
                    slug = "en-basico-2",
                    title = "Inglês básico 2",
                    subtitle = "Família e números",
                    icon = "👨‍👩‍👧",
                    questions = new[]
                    {
                        Q("translate", "Traduza para o inglês:", "Mãe",
                            new[] { "mother", "father", "sister", "brother" }, 0),
                        Q("translate", "Traduza para o português:", "three",
                            new[] { "três", "dois", "cinco", "dez" }, 0),
                        Q("translate", "Traduza para o inglês:", "Cachorro",
                            new[] { "dog", "cat", "bird", "fish" }, 0),
                        Q("translate", "Escolha em inglês a palavra para o número:", "7",
                            new[] { "seven", "six", "eight", "nine" }, 0),
                    }
                },
                new LessonEntry
                {
                    slug = "en-medio-1",
                    title = "Inglês médio 1",
                    subtitle = "Frases úteis e tempos verbais",
                    icon = "📗",
                    questions = new[]
                    {
                        Q("translate", "Traduza para o português:", "Could you help me, please?",
                            new[] { "Você poderia me ajudar, por favor?", "Você me odeia?", "Onde fica a saída?",
                                "Eu não entendo nada." }, 0),
                        Q("translate", "Complete a frase:",
                            "If I ___ you, I would accept the offer.",
                            new[] { "were", "was", "am", "had been" }, 0),
                        Q("translate", "Qual frase usa o Present Perfect corretamente?", "",
                            new[] { "I have finished my homework.", "I finish my homework yesterday.",
                                "I am finishing my homework tomorrow.", "I finished my homework now." }, 0),
                        Q("translate", "Traduza: The flight was delayed",
                            "The flight was delayed",
                            new[] { "O voo atrasou", "O voo foi cancelado", "O voo decolou cedo",
                                "O voo estava vazio" }, 0),
                        Q("translate", "Escolha a tradução para o inglês:", "sugestão",
                            new[] { "suggestion", "question", "complaint", "invitation" }, 0),
                    }
                }
            }
        };
    }

    static QuestionEntry Q(string type, string prompt, string phrase, string[] items, int correct)
    {
        return new QuestionEntry
        {
            type = type,
            prompt = prompt,
            phrase = phrase,
            choices = new ChoiceList { items = items ?? Array.Empty<string>() },
            correct = correct
        };
    }
}

namespace NumericalIntegrationLab.Numerics;


public static class NumericalIntegrator
{
    // Табличные узлы для квадратуры Чебышева.
    // В презентации указано, что действительные узлы существуют только для n = 1..7 и 9.
    private static readonly Dictionary<int, double[]> ChebyshevNodes = new()
    {
        [1] = [0.0],
        [2] = [-0.577350269189626, 0.577350269189626],
        [3] = [-0.707106781186548, 0.0, 0.707106781186548],
        [4] = [-0.794654472291766, -0.18759247408508, 0.18759247408508, 0.794654472291766],
        [5] = [-0.832497487000982, -0.374541409553581, 0.0, 0.374541409553581, 0.832497487000982],
        [6] =
        [
            -0.866246818107821,
            -0.422518653761112,
            -0.266635401516705,
            0.266635401516705,
            0.422518653761112,
            0.866246818107821
        ],
        [7] =
        [
            -0.883861700758049,
            -0.529656775285156,
            -0.323911810519908,
            0.0,
            0.323911810519908,
            0.529656775285156,
            0.883861700758049
        ],
        [9] =
        [
            -0.911589307728434,
            -0.601018655380241,
            -0.528761783057876,
            -0.167906184214806,
            0.0,
            0.167906184214806,
            0.528761783057876,
            0.601018655380241,
            0.911589307728434
        ]
    };

    public static double LeftRectangles(Func<double, double> function, double a, double b, int intervals)
    {
        EnsureIntervals(intervals);
        // Левые прямоугольники: берем значение функции в левой границе каждого отрезка.
        // Формула: integral ~= h * sum f(x_i-1).
        var h = (b - a) / intervals;
        var sum = 0.0;

        for (var i = 0; i < intervals; i++)
        {
            sum += Evaluate(function, a + i * h);
        }

        return h * sum;
    }

    public static double RightRectangles(Func<double, double> function, double a, double b, int intervals)
    {
        EnsureIntervals(intervals);
        // Правые прямоугольники: берем значение функции в правой границе каждого отрезка.
        // Формула: integral ~= h * sum f(x_i).
        var h = (b - a) / intervals;
        var sum = 0.0;

        for (var i = 1; i <= intervals; i++)
        {
            sum += Evaluate(function, a + i * h);
        }

        return h * sum;
    }

    public static double MiddleRectangles(Func<double, double> function, double a, double b, int intervals)
    {
        EnsureIntervals(intervals);
        // Средние прямоугольники: считаем функцию в середине каждого отрезка.
        // Обычно точнее левых и правых прямоугольников при том же n.
        var h = (b - a) / intervals;
        var sum = 0.0;

        for (var i = 0; i < intervals; i++)
        {
            sum += Evaluate(function, a + (i + 0.5) * h);
        }

        return h * sum;
    }

    public static double Trapezoids(Func<double, double> function, double a, double b, int intervals)
    {
        EnsureIntervals(intervals);
        // Метод трапеций: соседние точки соединяются прямой.
        // Крайние значения входят с коэффициентом 1/2, внутренние - полностью.
        var h = (b - a) / intervals;
        var sum = 0.5 * (Evaluate(function, a) + Evaluate(function, b));

        for (var i = 1; i < intervals; i++)
        {
            sum += Evaluate(function, a + i * h);
        }

        return h * sum;
    }

    public static double Simpson(Func<double, double> function, double a, double b, int intervals)
    {
        EnsureIntervals(intervals);
        // Метод Симпсона строит параболы по парам отрезков.
        // Поэтому количество отрезков n обязательно должно быть четным.
        if (intervals % 2 != 0)
        {
            throw new ArgumentException("Для метода Симпсона число отрезков n должно быть четным.");
        }

        var h = (b - a) / intervals;
        var oddSum = 0.0;
        var evenSum = 0.0;

        for (var i = 1; i < intervals; i++)
        {
            if (i % 2 == 0)
            {
                evenSum += Evaluate(function, a + i * h);
            }
            else
            {
                oddSum += Evaluate(function, a + i * h);
            }
        }

        return h / 3.0 * (Evaluate(function, a) + Evaluate(function, b) + 4.0 * oddSum + 2.0 * evenSum);
    }

    public static double CubicSplines(Func<double, double> function, double a, double b, int intervals)
    {
        // intervals - это количество элементарных отрезков, на которые делим [a; b].
        // Для сплайна нужно минимум 1 отрезок.
        EnsureIntervals(intervals);

        // Метод кубических сплайнов: на каждом отрезке строится кубический полином.
        // Здесь используется натуральный сплайн: вторые производные на концах равны нулю.

        if (a > b)
        {
            // Если пользователь ввел границы наоборот, меняем их местами.
            // Интеграл при смене порядка границ меняет знак, поэтому ставим минус.
            return -CubicSplines(function, b, a, intervals);
        }

        if (intervals == 1)
        {
            // На одном отрезке внутренних узлов нет, полноценный кубический сплайн не строится.
            // В этом случае натуральный сплайн фактически дает линейное приближение,
            // то есть результат совпадает с методом трапеций.
            return Trapezoids(function, a, b, intervals);
        }

        // x - узлы сетки: x0, x1, ..., xn.
        // y - значения функции в этих узлах: y_i = f(x_i).
        // Точек всегда на 1 больше, чем отрезков.
        var x = new double[intervals + 1];
        var y = new double[intervals + 1];

        // В этой реализации используем равномерный шаг.
        var h = (b - a) / intervals;

        for (var i = 0; i <= intervals; i++)
        {
            // Заполняем таблицу значений функции, по которой будет строиться сплайн.
            x[i] = a + i * h;
            y[i] = Evaluate(function, x[i]);
        }

        // Находим вторые производные сплайна во всех узлах.
        // Они нужны, чтобы соседние кубические полиномы гладко стыковались.
        var secondDerivatives = BuildNaturalSplineSecondDerivatives(x, y);

        // Здесь будет накапливаться сумма интегралов по всем маленьким отрезкам.
        var integral = 0.0;

        for (var i = 1; i <= intervals; i++)
        {
            // Рассматриваем i-й отрезок [x[i-1]; x[i]].
            // Для него строится кубический полином:
            // S_i(x) = a_i + b_i*(x - x[i-1]) + c_i*(x - x[i-1])^2 + d_i*(x - x[i-1])^3.

            // Интегрируем каждый кубический полином:
            // a_i*h + b_i*h^2/2 + c_i*h^3/3 + d_i*h^4/4.
            var hi = x[i] - x[i - 1];

            // a_i - значение функции в левой точке отрезка.
            var ai = y[i - 1];

            // b_i отвечает за линейную часть кубического полинома.
            // Формула учитывает наклон между двумя точками и поправку через вторые производные.
            var bi = (y[i] - y[i - 1]) / hi - hi * (2.0 * secondDerivatives[i - 1] + secondDerivatives[i]) / 6.0;

            // c_i связан со второй производной в левой точке отрезка.
            var ci = secondDerivatives[i - 1] / 2.0;

            // d_i показывает, как вторая производная меняется от левого узла к правому.
            var di = (secondDerivatives[i] - secondDerivatives[i - 1]) / (6.0 * hi);

            // Добавляем площадь под текущим кубическим полиномом к общей сумме.
            integral += ai * hi
                + bi * Math.Pow(hi, 2) / 2.0
                + ci * Math.Pow(hi, 3) / 3.0
                + di * Math.Pow(hi, 4) / 4.0;
        }

        // Итоговый интеграл - сумма площадей по всем отрезкам.
        return integral;
    }

    public static double MonteCarloClassic(Func<double, double> function, double a, double b, int samples, int seed)
    {
        EnsureSamples(samples);
        // Классический Монте-Карло: случайно выбираем x на [a; b],
        // считаем среднее значение функции и умножаем на длину отрезка.
        var random = new Random(seed);
        var sum = 0.0;

        for (var i = 0; i < samples; i++)
        {
            var x = a + (b - a) * random.NextDouble();
            sum += Evaluate(function, x);
        }

        return (b - a) / samples * sum;
    }

    public static double MonteCarloGeometric(Func<double, double> function, double a, double b, int samples, int seed)
    {
        // Проверяем, что количество случайных точек положительное.
        // Чем больше samples, тем точнее результат, но тем дольше расчет.
        EnsureSamples(samples);

        // Геометрический Монте-Карло: случайные точки бросаются в прямоугольник,
        // затем считаем долю точек, попавших под график функции.

        // Если пользователь ввел a > b, все равно строим прямоугольник слева направо.
        // Знак интеграла восстановим в конце через переменную sign.
        var left = Math.Min(a, b);
        var right = Math.Max(a, b);
        var sign = a <= b ? 1.0 : -1.0;

        // Находим нижнюю и верхнюю границы прямоугольника по оси Y.
        // bottom и top подбираются так, чтобы график функции помещался в прямоугольник.
        var (bottom, top) = EstimateBounds(function, left, right);

        // Если высота прямоугольника почти нулевая, площадь тоже нулевая.
        // Значит интеграл для такой функции на этом отрезке равен 0.
        if (Math.Abs(top - bottom) < double.Epsilon)
        {
            return 0.0;
        }

        // seed нужен, чтобы случайные точки можно было повторить.
        // При одинаковом seed метод выдаст одинаковый результат.
        var random = new Random(seed);

        // positiveHits - точки, попавшие в положительную часть площади под графиком.
        // negativeHits - точки, попавшие в отрицательную часть, если функция ниже оси X.
        var positiveHits = 0;
        var negativeHits = 0;

        for (var i = 0; i < samples; i++)
        {
            // Генерируем случайную точку (x, y) внутри прямоугольника:
            // x лежит на [left; right], y лежит на [bottom; top].
            var x = left + (right - left) * random.NextDouble();
            var y = bottom + (top - bottom) * random.NextDouble();

            // Считаем высоту графика функции в этой точке x.
            var fx = Evaluate(function, x);

            // Если функция положительная, точка считается попавшей под график,
            // когда y находится между осью X и значением f(x).
            if (fx >= 0.0 && y >= 0.0 && y <= fx)
            {
                positiveHits++;
            }
            // Если функция отрицательная, площадь находится ниже оси X.
            // Такие попадания вычитаются из результата.
            else if (fx < 0.0 && y <= 0.0 && y >= fx)
            {
                negativeHits++;
            }
        }

        // Площадь всего прямоугольника Sr из презентации.
        var rectangleArea = (right - left) * (top - bottom);

        // Формула из презентации: integral ~= k / n * Sr.
        // Здесь k = positiveHits - negativeHits, чтобы учитывать участки ниже оси X.
        return sign * rectangleArea * (positiveHits - negativeHits) / samples;
    }

    public static double Gauss(Func<double, double> function, double a, double b, int degree)
    {
        if (degree < 1 || degree > 64)
        {
            throw new ArgumentException("Для метода Гаусса задайте степень от 1 до 64.");
        }

        // Квадратура Гаусса: узлы - корни полинома Лежандра,
        // веса считаются через производную полинома Лежандра.
        var sum = 0.0;

        for (var i = 1; i <= degree; i++)
        {
            // Начальное приближение корня из презентации, дальше уточняем методом Ньютона.
            var t = Math.Cos(Math.PI * (4.0 * i - 1.0) / (4.0 * degree + 2.0));

            for (var iteration = 0; iteration < 100; iteration++)
            {
                var pn = Legendre(degree, t);
                var derivative = LegendreDerivative(degree, t);
                var next = t - pn / derivative;

                if (Math.Abs(next - t) < 1e-15)
                {
                    t = next;
                    break;
                }

                t = next;
            }

            var weight = 2.0 / ((1.0 - t * t) * Math.Pow(LegendreDerivative(degree, t), 2));
            // Переносим узел t из [-1; 1] в пользовательский интервал [a; b].
            var x = TransformFromUnitInterval(a, b, t);
            sum += weight * Evaluate(function, x);
        }

        return (b - a) / 2.0 * sum;
    }

    public static double Chebyshev(Func<double, double> function, double a, double b, int degree)
    {
        if (!ChebyshevNodes.TryGetValue(degree, out var nodes))
        {
            throw new ArgumentException("Для метода Чебышева допустимы n = 1, 2, 3, 4, 5, 6, 7 или 9.");
        }

        // Квадратура Чебышева: все веса одинаковые и равны 2/n.
        // Узлы берем из таблицы ChebyshevNodes выше.
        var weight = 2.0 / degree;
        var sum = 0.0;

        foreach (var t in nodes)
        {
            sum += weight * Evaluate(function, TransformFromUnitInterval(a, b, t));
        }

        return (b - a) / 2.0 * sum;
    }

    private static double[] BuildNaturalSplineSecondDerivatives(IReadOnlyList<double> x, IReadOnlyList<double> y)
    {
        // Решаем трехдиагональную систему для вторых производных натурального сплайна.
        // Вторые производные нужны, чтобы построить гладкие кубические полиномы на каждом отрезке.
        // В натуральном сплайне на концах принимается условие: S''(x0) = 0 и S''(xn) = 0.
        var intervals = x.Count - 1;

        // Уравнения составляются только для внутренних точек.
        // Например, если точек 6, то отрезков 5, а внутренних точек 4.
        var equationCount = intervals - 1;

        // secondDerivatives[i] хранит значение второй производной сплайна в точке x[i].
        // Первый и последний элементы останутся нулями из-за натуральных граничных условий.
        var secondDerivatives = new double[x.Count];

        if (equationCount == 0)
        {
            // Если есть только один отрезок, внутренних точек нет.
            // Для такого случая сплайн фактически сводится к прямой, вторые производные равны 0.
            return secondDerivatives;
        }

        // Трехдиагональная система имеет ненулевые коэффициенты только на трех диагоналях:
        // lower    - нижняя диагональ;
        // diagonal - главная диагональ;
        // upper    - верхняя диагональ;
        // rightSide - правая часть системы.
        var lower = new double[equationCount];
        var diagonal = new double[equationCount];
        var upper = new double[equationCount];
        var rightSide = new double[equationCount];

        for (var row = 0; row < equationCount; row++)
        {
            // i - индекс внутренней точки x[i], для которой составляется уравнение.
            var i = row + 1;

            // hLeft и hRight - длины соседних отрезков слева и справа от внутренней точки.
            var hLeft = x[i] - x[i - 1];
            var hRight = x[i + 1] - x[i];

            // Заполняем коэффициенты трехдиагональной системы для натурального кубического сплайна.
            // На первой строке lower = 0, потому что второй производной в левой граничной точке нет в системе.
            // На последней строке upper = 0 по той же причине для правой граничной точки.
            lower[row] = row == 0 ? 0.0 : hLeft;
            diagonal[row] = 2.0 * (hLeft + hRight);
            upper[row] = row == equationCount - 1 ? 0.0 : hRight;

            // Правая часть показывает, как меняется наклон функции на соседних отрезках.
            // Если наклон меняется сильнее, вторая производная сплайна будет больше.
            rightSide[row] = 6.0 * ((y[i + 1] - y[i]) / hRight - (y[i] - y[i - 1]) / hLeft);
        }

        // Прямой ход метода прогонки: зануляем нижнюю диагональ.
        // После этого систему можно решить обратным ходом снизу вверх.
        for (var i = 1; i < equationCount; i++)
        {
            var multiplier = lower[i] / diagonal[i - 1];
            diagonal[i] -= multiplier * upper[i - 1];
            rightSide[i] -= multiplier * rightSide[i - 1];
        }

        // Начинаем обратный ход с последнего внутреннего узла.
        // intervals - 1 как раз указывает на последний внутренний индекс массива secondDerivatives.
        secondDerivatives[intervals - 1] = rightSide[equationCount - 1] / diagonal[equationCount - 1];

        // Обратный ход метода прогонки: находим оставшиеся вторые производные.
        for (var i = equationCount - 2; i >= 0; i--)
        {
            secondDerivatives[i + 1] = (rightSide[i] - upper[i] * secondDerivatives[i + 2]) / diagonal[i];
        }

        // Возвращаем массив вторых производных.
        // Потом CubicSplines использует их для коэффициентов b, c, d кубического полинома.
        return secondDerivatives;
    }

    private static (double Bottom, double Top) EstimateBounds(Func<double, double> function, double a, double b)
    {
        // Для геометрического Монте-Карло автоматически подбираем высоту прямоугольника.
        // Берем минимум и максимум функции на плотной сетке и добавляем небольшой запас.
        const int gridSize = 2_000;
        var min = 0.0;
        var max = 0.0;

        for (var i = 0; i <= gridSize; i++)
        {
            var x = a + (b - a) * i / gridSize;
            var value = Evaluate(function, x);
            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }

        var padding = Math.Max((max - min) * 0.02, 1e-12);
        return (min - padding, max + padding);
    }

    private static double TransformFromUnitInterval(double a, double b, double t)
    {
        // Формула перехода из [-1; 1] в [a; b] для методов Гаусса и Чебышева.
        return (a + b) / 2.0 + (b - a) / 2.0 * t;
    }

    private static double Legendre(int degree, double t)
    {
        // Рекуррентное вычисление полинома Лежандра P_n(t).
        if (degree == 0)
        {
            return 1.0;
        }

        if (degree == 1)
        {
            return t;
        }

        var previous = 1.0;
        var current = t;

        for (var k = 1; k < degree; k++)
        {
            var next = ((2.0 * k + 1.0) * t * current - k * previous) / (k + 1.0);
            previous = current;
            current = next;
        }

        return current;
    }

    private static double LegendreDerivative(int degree, double t)
    {
        // Производная P'_n(t), нужна для метода Ньютона и весов Гаусса.
        return degree * (Legendre(degree - 1, t) - t * Legendre(degree, t)) / (1.0 - t * t);
    }

    private static double Evaluate(Func<double, double> function, double x)
    {
        var value = function(x);
        if (!double.IsFinite(value))
        {
            throw new InvalidOperationException("В одной из точек функция не является конечным числом.");
        }

        return value;
    }

    private static void EnsureIntervals(int intervals)
    {
        if (intervals < 1)
        {
            throw new ArgumentException("Число отрезков n должно быть больше нуля.");
        }
    }

    private static void EnsureSamples(int samples)
    {
        if (samples < 1)
        {
            throw new ArgumentException("Количество случайных точек должно быть больше нуля.");
        }
    }
}


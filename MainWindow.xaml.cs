using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using NCalc;
using NumericalIntegrationLab.Models;
using NumericalIntegrationLab.Numerics;

namespace NumericalIntegrationLab;

public partial class MainWindow : Window
{
    // Индексы пунктов ComboBox. По ним выбираем, какие поля показывать и какой метод считать.
    private const int RectanglesMethod = 0;
    private const int TrapezoidsMethod = 1;
    private const int SimpsonMethod = 2;
    private const int SplinesMethod = 3;
    private const int MonteCarloClassicMethod = 4;
    private const int MonteCarloGeometricMethod = 5;
    private const int GaussMethod = 6;
    private const int ChebyshevMethod = 7;

    public ObservableCollection<IntegrationResult> Results { get; } = [];

    public MainWindow()
    {
        InitializeComponent();
        ResultsGrid.ItemsSource = Results;
        UpdateVisibleFields();
        StatusTextBlock.Text = "Введите функцию в формате NCalc и нажмите «Рассчитать».";
    }

    private async void CalculateButton_Click(object sender, RoutedEventArgs e)
    {
        await CalculateAsync();
    }

    private void MethodComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        UpdateVisibleFields();
        if (StatusTextBlock is null)
        {
            return;
        }

        Results.Clear();
        StatusTextBlock.Text = "Введите параметры и нажмите «Рассчитать».";
    }

    private async void ExampleButton_Click(object sender, RoutedEventArgs e)
    {
        MethodComboBox.SelectedIndex = RectanglesMethod;
        FunctionTextBox.Text = "Exp(-Pow(x, 2))";
        AValueTextBox.Text = "0";
        BValueTextBox.Text = "1";
        IntervalsTextBox.Text = "20";
        SamplesTextBox.Text = "50000";
        GaussDegreeTextBox.Text = "5";
        ChebyshevDegreeTextBox.Text = "5";
        SeedTextBox.Text = "2026";
        await CalculateAsync();
    }

    private async Task CalculateAsync()
    {
        // Расчет запускается в фоне, чтобы окно не зависало при больших N в Монте-Карло.
        Results.Clear();
        StatusTextBlock.Text = "Идет расчет...";
        CalculateButton.IsEnabled = false;
        ExampleButton.IsEnabled = false;
        MethodComboBox.IsEnabled = false;

        try
        {
            var input = new CalculationInput(
                MethodComboBox.SelectedIndex,
                FunctionTextBox.Text,
                AValueTextBox.Text,
                BValueTextBox.Text,
                IntervalsTextBox.Text,
                SamplesTextBox.Text,
                GaussDegreeTextBox.Text,
                ChebyshevDegreeTextBox.Text,
                SeedTextBox.Text);
            var rows = await Task.Run(() => BuildResults(input));

            foreach (var row in rows)
            {
                Results.Add(row);
            }

            StatusTextBlock.Text = "Готово.";
        }
        catch (Exception exception)
        {
            StatusTextBlock.Text = exception.Message;
        }
        finally
        {
            CalculateButton.IsEnabled = true;
            ExampleButton.IsEnabled = true;
            MethodComboBox.IsEnabled = true;
        }
    }

    private static List<IntegrationResult> BuildResults(CalculationInput input)
    {
        // Здесь из текстовых полей собираются параметры и запускается только выбранный метод.
        // Прямоугольники оставлены одним пунктом и выводят сразу левый, правый и средний варианты.
        var rows = new List<IntegrationResult>();
        var expression = new NCalc.Expression(input.FunctionText, EvaluateOptions.IgnoreCase);
        expression.Parameters["pi"] = Math.PI;
        expression.Parameters["e"] = Math.E;

        Func<double, double> function = x =>
        {
            expression.Parameters["x"] = x;
            var value = Convert.ToDouble(expression.Evaluate(), CultureInfo.InvariantCulture);

            if (!double.IsFinite(value))
            {
                throw new InvalidOperationException("В одной из точек функция не является конечным числом.");
            }

            return value;
        };

        var a = ReadDouble(input.AValueText, "a");
        var b = ReadDouble(input.BValueText, "b");

        if (Math.Abs(a - b) < double.Epsilon)
        {
            throw new ArgumentException("Пределы интегрирования a и b не должны совпадать.");
        }

        switch (input.MethodIndex)
        {
            case RectanglesMethod:
                // Один блок интерфейса для трех методов прямоугольников.
                var rectangleIntervals = ReadInt(input.IntervalsText, "n");
                var rectangleParameter = $"n = {rectangleIntervals}";
                AddResult(
                    rows,
                    "Левые прямоугольники",
                    rectangleParameter,
                    "h * Σ f(xᵢ₋₁)",
                    () => NumericalIntegrator.LeftRectangles(function, a, b, rectangleIntervals));
                AddResult(
                    rows,
                    "Правые прямоугольники",
                    rectangleParameter,
                    "h * Σ f(xᵢ)",
                    () => NumericalIntegrator.RightRectangles(function, a, b, rectangleIntervals));
                AddResult(
                    rows,
                    "Средние прямоугольники",
                    rectangleParameter,
                    "h * Σ f((xᵢ₋₁ + xᵢ) / 2)",
                    () => NumericalIntegrator.MiddleRectangles(function, a, b, rectangleIntervals));
                break;

            case TrapezoidsMethod:
                // Трапеции используют только функцию, границы и количество отрезков n.
                var trapezoidIntervals = ReadInt(input.IntervalsText, "n");
                AddResult(
                    rows,
                    "Метод трапеций",
                    $"n = {trapezoidIntervals}",
                    "1/2 * Σ hᵢ(yᵢ₋₁ + yᵢ)",
                    () => NumericalIntegrator.Trapezoids(function, a, b, trapezoidIntervals));
                break;

            case SimpsonMethod:
                // Для Симпсона n должно быть четным, проверка находится в NumericalIntegrator.Simpson.
                var simpsonIntervals = ReadInt(input.IntervalsText, "n");
                AddResult(
                    rows,
                    "Метод Симпсона",
                    $"n = {simpsonIntervals}",
                    "h/3 * (y₀ + 4Σy₂ᵢ₋₁ + 2Σy₂ᵢ + yₙ)",
                    () => NumericalIntegrator.Simpson(function, a, b, simpsonIntervals));
                break;

            case SplinesMethod:
                // Сплайны тоже используют разбиение на n отрезков.
                var splineIntervals = ReadInt(input.IntervalsText, "n");
                AddResult(
                    rows,
                    "Метод кубических сплайнов",
                    $"n = {splineIntervals}",
                    "Σ(aᵢhᵢ + bᵢhᵢ²/2 + cᵢhᵢ³/3 + dᵢhᵢ⁴/4)",
                    () => NumericalIntegrator.CubicSplines(function, a, b, splineIntervals));
                break;

            case MonteCarloClassicMethod:
                // Классический Монте-Карло использует количество случайных точек и seed.
                var classicSamples = ReadInt(input.SamplesText, "точки Монте-Карло");
                var classicSeed = ReadInt(input.SeedText, "seed");
                AddResult(
                    rows,
                    "Классический Монте-Карло",
                    $"N = {classicSamples}",
                    "(b - a) / N * Σ f(xᵢ)",
                    () => NumericalIntegrator.MonteCarloClassic(function, a, b, classicSamples, classicSeed));
                break;

            case MonteCarloGeometricMethod:
                // Геометрический Монте-Карло бросает случайные точки в прямоугольник.
                var geometricSamples = ReadInt(input.SamplesText, "точки Монте-Карло");
                var geometricSeed = ReadInt(input.SeedText, "seed");
                AddResult(
                    rows,
                    "Геометрический Монте-Карло",
                    $"N = {geometricSamples}",
                    "k / N * Sᵣ",
                    () => NumericalIntegrator.MonteCarloGeometric(function, a, b, geometricSamples, geometricSeed));
                break;

            case GaussMethod:
                // Для Гаусса пользователь задает степень квадратуры.
                var gaussDegree = ReadInt(input.GaussDegreeText, "степень Гаусса");
                AddResult(
                    rows,
                    "Квадратура Гаусса",
                    $"n = {gaussDegree}",
                    "(b - a)/2 * Σ Aᵢf(xᵢ)",
                    () => NumericalIntegrator.Gauss(function, a, b, gaussDegree));
                break;

            case ChebyshevMethod:
                // Для Чебышева допустимы только степени, для которых есть действительные узлы.
                var chebyshevDegree = ReadInt(input.ChebyshevDegreeText, "степень Чебышева");
                AddResult(
                    rows,
                    "Квадратура Чебышева",
                    $"n = {chebyshevDegree}",
                    "(b - a)/2 * Σ (2/n)f(xᵢ)",
                    () => NumericalIntegrator.Chebyshev(function, a, b, chebyshevDegree));
                break;

            default:
                throw new ArgumentException("Выберите метод интегрирования.");
        }

        return rows;
    }

    private static void AddResult(List<IntegrationResult> results, string method, string parameters, string formula, Func<double> calculate)
    {
        try
        {
            results.Add(new IntegrationResult(method, Format(calculate()), parameters, formula));
        }
        catch (Exception exception)
        {
            results.Add(new IntegrationResult(method, $"Ошибка: {exception.Message}", parameters, formula));
        }
    }

    private static double ReadDouble(string text, string fieldName)
    {
        var normalized = text.Trim().Replace(',', '.');
        if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value))
        {
            return value;
        }

        throw new ArgumentException($"Поле \"{fieldName}\" должно быть числом.");
    }

    private static int ReadInt(string text, string fieldName)
    {
        if (int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        throw new ArgumentException($"Поле \"{fieldName}\" должно быть целым числом.");
    }

    private static string Format(double value)
    {
        return value.ToString("G15", CultureInfo.CurrentCulture);
    }

    private void UpdateVisibleFields()
    {
        // При смене метода скрываем поля, которые для него не нужны.
        if (MethodComboBox is null || IntervalsPanel is null)
        {
            return;
        }

        var method = MethodComboBox.SelectedIndex;
        var usesIntervals = method is RectanglesMethod or TrapezoidsMethod or SimpsonMethod or SplinesMethod;
        var usesMonteCarlo = method is MonteCarloClassicMethod or MonteCarloGeometricMethod;
        var usesGauss = method == GaussMethod;
        var usesChebyshev = method == ChebyshevMethod;

        IntervalsPanel.Visibility = usesIntervals ? Visibility.Visible : Visibility.Collapsed;
        SamplesPanel.Visibility = usesMonteCarlo ? Visibility.Visible : Visibility.Collapsed;
        SeedPanel.Visibility = usesMonteCarlo ? Visibility.Visible : Visibility.Collapsed;
        QuadraturePanel.Visibility = usesGauss || usesChebyshev ? Visibility.Visible : Visibility.Collapsed;
        GaussDegreePanel.Visibility = usesGauss ? Visibility.Visible : Visibility.Collapsed;
        ChebyshevDegreePanel.Visibility = usesChebyshev ? Visibility.Visible : Visibility.Collapsed;
        System.Windows.Controls.Grid.SetColumn(GaussDegreePanel, 0);
        System.Windows.Controls.Grid.SetColumn(ChebyshevDegreePanel, 0);
    }

    private sealed record CalculationInput(
        int MethodIndex,
        string FunctionText,
        string AValueText,
        string BValueText,
        string IntervalsText,
        string SamplesText,
        string GaussDegreeText,
        string ChebyshevDegreeText,
        string SeedText);
}

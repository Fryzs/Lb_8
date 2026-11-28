using System.Globalization;
using System.Media;

namespace Lb_8
{
    /// <summary>
    /// Розрахунок ціни товару з перевіркою полів:
    /// код і кількість — лише цифри, назва — без цифр, ціна — дробове число
    /// з однією комою, знижка — 1–2 цифри.
    /// </summary>
    public partial class Form1 : Form
    {
        // Дробові числа вводяться з комою незалежно від мови Windows
        // (раніше на англійській системі "1,5" читалось як 15).
        private static readonly NumberFormatInfo CommaDecimal = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "" };

        private const int MaxDiscountDigits = 2;

        public Form1()
        {
            InitializeComponent();
            UiTheme.Theme.Apply(this);
            textBox5.MaxLength = MaxDiscountDigits;
        }

        // ═══════════════════════════════════════════════════════════════════════
        //  Спільні обробники полів
        // ═══════════════════════════════════════════════════════════════════════

        private static void Reject(KeyPressEventArgs e)
        {
            e.Handled = true;
            SystemSounds.Beep.Play();
        }

        private static bool IsControlKey(char c) => char.IsControl(c); // Backspace, Ctrl+C/V/X тощо

        private static void MarkInvalid(TextBox textBox, bool invalid)
        {
            textBox.BackColor = invalid ? Color.Red : SystemColors.Window;
        }

        // Обов'язкове поле: порожнє підсвічується червоним, фокус повертається до нього.
        private void RequiredField_Leave(object sender, EventArgs e)
        {
            var textBox = (TextBox)sender;
            bool invalid = textBox.Text.Length == 0;
            MarkInvalid(textBox, invalid);
            if (invalid)
            {
                SystemSounds.Beep.Play();
                textBox.Focus();
            }
        }

        // Enter — перехід до наступного поля. Раніше обробник був підписаний і на
        // KeyDown, і на KeyUp, тож фокус перестрибував через поле, а Enter ще й
        // давав звуковий сигнал у цифрових полях.
        private void Field_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            SelectNextControl((Control)sender, true, true, false, true);
        }

        // ═══════════════════════════════════════════════════════════════════════
        //  Фільтри символів
        // ═══════════════════════════════════════════════════════════════════════

        // Код товару: лише цифри.
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && !IsControlKey(e.KeyChar))
                Reject(e);
        }

        // Назва товару: без цифр.
        private void textBox2_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsDigit(e.KeyChar))
                Reject(e);
        }

        // Ціна: цифри та одна кома, не на початку.
        private void textBox3_KeyPress(object sender, KeyPressEventArgs e)
        {
            var textBox = (TextBox)sender;
            if (e.KeyChar == ',')
            {
                bool hasComma = textBox.Text.Contains(',') && !textBox.SelectedText.Contains(',');
                if (textBox.SelectionStart == 0 || hasComma)
                    Reject(e);
            }
            else if (!char.IsDigit(e.KeyChar) && !IsControlKey(e.KeyChar))
            {
                Reject(e);
            }
        }

        // Кількість: лише цифри.
        private void textBox4_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && !IsControlKey(e.KeyChar))
                Reject(e);
        }

        // Знижка: лише цифри (без сигналу, як і раніше).
        private void textBox5_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && !IsControlKey(e.KeyChar))
            {
                e.Handled = true;
                textBox5.BackColor = SystemColors.Window;
            }
        }

        // Знижка: 1–2 цифри.
        private void textBox5_Leave(object sender, EventArgs e)
        {
            var textBox = (TextBox)sender;
            bool invalid = textBox.Text.Length == 0 || textBox.Text.Length > MaxDiscountDigits;
            MarkInvalid(textBox, invalid);
            if (invalid)
            {
                SystemSounds.Beep.Play();
                textBox.Focus();
            }
        }

        // ═══════════════════════════════════════════════════════════════════════
        //  Кнопки
        // ═══════════════════════════════════════════════════════════════════════

        private IEnumerable<TextBox> InputFields => new[] { textBox1, textBox2, textBox3, textBox4, textBox5 };

        // Result
        private void button1_Click(object sender, EventArgs e)
        {
            var empty = InputFields.FirstOrDefault(t => t.Text.Length == 0);
            if (empty != null)
            {
                MessageBox.Show(this, "Не заповнені всі рядки!", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                MarkInvalid(empty, true);
                empty.Focus();
                return;
            }

            // Вставлений через буфер обміну текст оминає фільтри клавіатури,
            // тому числа ще раз перевіряються (раніше "12," чи "abc" аварійно
            // закривали програму).
            if (!TryParseNumber(textBox3, out decimal price) ||
                !TryParseNumber(textBox4, out decimal quantity) ||
                !TryParseNumber(textBox5, out decimal discount))
            {
                return;
            }

            decimal result = price * quantity * (1 - discount / 100m);
            textBox6.Text = result.ToString("0.##", CommaDecimal);
            textBox1.Focus();
        }

        private bool TryParseNumber(TextBox textBox, out decimal value)
        {
            if (decimal.TryParse(textBox.Text, NumberStyles.AllowDecimalPoint, CommaDecimal, out value))
                return true;

            MessageBox.Show(this, $"Неправильне число: «{textBox.Text}».", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            MarkInvalid(textBox, true);
            textBox.Focus();
            return false;
        }

        // Clean
        private void button2_Click(object sender, EventArgs e)
        {
            foreach (var textBox in InputFields.Append(textBox6))
            {
                textBox.Text = "";
                MarkInvalid(textBox, false);
            }
            textBox1.Focus();
        }
    }
}

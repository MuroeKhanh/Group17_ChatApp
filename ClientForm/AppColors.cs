
using System.Drawing;

public static class AppColors
{
    public static readonly Color Primary =
        ColorTranslator.FromHtml("#2563EB");

    public static readonly Color PrimaryHover =
        ColorTranslator.FromHtml("#1D4ED8");

    public static readonly Color Background =
        ColorTranslator.FromHtml("#F1F5F9");

    public static readonly Color Surface =
        ColorTranslator.FromHtml("#FFFFFF");

    public static readonly Color Selected =
        ColorTranslator.FromHtml("#DBEAFE");

    public static readonly Color TextPrimary =
        ColorTranslator.FromHtml("#0F172A");

    public static readonly Color TextSecondary =
        ColorTranslator.FromHtml("#475569");

    public static readonly Color Border =
        ColorTranslator.FromHtml("#E2E8F0");

    public static readonly Color ReceivedMessage =
        ColorTranslator.FromHtml("#F1F5F9");

    public static readonly Color SentMessage =
        ColorTranslator.FromHtml("#2563EB");

    public static readonly Color Online =
        ColorTranslator.FromHtml("#16A34A");

    public static readonly Color Danger =
        ColorTranslator.FromHtml("#DC2626");

    // Chữ đỏ trên nền sáng (Danger dùng làm nền nút)
    public static readonly Color DangerText =
        ColorTranslator.FromHtml("#B91C1C");

    public static readonly Color OnlineText =
        ColorTranslator.FromHtml("#15803D");

    // Viền ô nhập: đậm hơn Border để nhìn rõ ô
    public static readonly Color InputBorder =
        ColorTranslator.FromHtml("#94A3B8");

    // Viền dòng lời mời kết bạn
    public static readonly Color LoiMoiBorder =
        ColorTranslator.FromHtml("#93C5FD");

    // Nền ô nhập tin nhắn: hơi khác nền trắng quanh nó
    public static readonly Color InputSurface =
        ColorTranslator.FromHtml("#F8FAFC");
}

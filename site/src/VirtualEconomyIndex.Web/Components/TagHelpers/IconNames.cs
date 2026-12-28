namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>Names of the symbols in <c>wwwroot/images/icons.svg</c>. Every name is one <c>&lt;symbol&gt;</c> of the sprite.</summary>
public static class IconNames
{
    public const string ArrowUp = "arrow-up";
    public const string ArrowDown = "arrow-down";
    public const string Search = "search";
    public const string Menu = "menu";
    public const string X = "x";
    public const string Moon = "moon";
    public const string Sun = "sun";
    public const string Monitor = "monitor";
    public const string Star = "star";
    public const string StarFilled = "star-filled";
    public const string Check = "check";
    public const string Minus = "minus";
    public const string Plus = "plus";
    public const string ChevronDown = "chevron-down";
    public const string ChevronUp = "chevron-up";
    public const string ChevronLeft = "chevron-left";
    public const string ChevronRight = "chevron-right";
    public const string Lock = "lock";
    public const string ImageOff = "image-off";
    public const string Inbox = "inbox";
    public const string AlertCircle = "alert-circle";
    public const string AlertTriangle = "alert-triangle";
    public const string Info = "info";
    public const string CheckCircle = "check-circle";
    public const string ExternalLink = "external-link";
    public const string Copy = "copy";
    public const string Link = "link";
    public const string ZoomIn = "zoom-in";
    public const string ZoomOut = "zoom-out";
    public const string RotateCcw = "rotate-ccw";
    public const string Bell = "bell";
    public const string Download = "download";
    public const string Loader = "loader";
    public const string List = "list";
    public const string HelpCircle = "help-circle";
    public const string User = "user";
    public const string Trash = "trash";
    public const string Gamepad = "gamepad";
    public const string Coins = "coins";
    public const string TrendingUp = "trending-up";
    public const string Scale = "scale";
    public const string Calculator = "calculator";
    public const string BookOpen = "book-open";
    public const string Home = "home";
    public const string Chart = "chart";

    /// <summary>Every icon name the sprite holds.</summary>
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        ArrowUp,
        ArrowDown,
        Search,
        Menu,
        X,
        Moon,
        Sun,
        Monitor,
        Star,
        StarFilled,
        Check,
        Minus,
        Plus,
        ChevronDown,
        ChevronUp,
        ChevronLeft,
        ChevronRight,
        Lock,
        ImageOff,
        Inbox,
        AlertCircle,
        AlertTriangle,
        Info,
        CheckCircle,
        ExternalLink,
        Copy,
        Link,
        ZoomIn,
        ZoomOut,
        RotateCcw,
        Bell,
        Download,
        Loader,
        List,
        HelpCircle,
        User,
        Trash,
        Gamepad,
        Coins,
        TrendingUp,
        Scale,
        Calculator,
        BookOpen,
        Home,
        Chart,
    };
}

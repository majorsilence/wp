// Replaces the empty exception classes in libwpd's libwpd_internal.h (VersionException, FileException, ParseException ...).
// libwpd uses them for control flow on damaged input, so the port keeps them as exceptions and catches them in the same places.

namespace Majorsilence.Wpd;

/// <summary>Base of every exception the libwpd port throws on purpose.</summary>
public class WpdException : Exception
{
    /// <summary>Creates the exception.</summary>
    public WpdException() { }

    /// <summary>Creates the exception with a message.</summary>
    public WpdException(string message) : base(message) { }

    /// <summary>Creates the exception with a message and cause.</summary>
    public WpdException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>The file is a version this parser cannot read. (libwpd <c>VersionException</c>.)</summary>
public sealed class WpdVersionException : WpdException { }

/// <summary>The stream ended or was unreadable. (libwpd <c>FileException</c>.)</summary>
public sealed class WpdFileException : WpdException { }

/// <summary>The data is not valid for its format. (libwpd <c>ParseException</c>.)</summary>
public sealed class WpdParseException : WpdException { }

/// <summary>Any other failure inside the parser. (libwpd <c>GenericException</c>.)</summary>
public sealed class WpdGenericException : WpdException { }

/// <summary>The document is encrypted in a way this parser cannot decrypt. (libwpd <c>UnsupportedEncryptionException</c>.)</summary>
public sealed class WpdUnsupportedEncryptionException : WpdException { }

/// <summary>The document is encrypted and a password would unlock it. (libwpd <c>SupportedEncryptionException</c>.)</summary>
public sealed class WpdSupportedEncryptionException : WpdException { }

/// <summary>A password was supplied and it is wrong. (libwpd <c>WrongPasswordException</c>.)</summary>
public sealed class WpdWrongPasswordException : WpdException { }

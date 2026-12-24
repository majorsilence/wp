// Original to this port (not from libwpd): gives the editor's own WP6 reader the pictures that the ported classes decode.

#nullable disable
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpd;

/// <summary>
/// A box in a WordPerfect 6 document: its size in inches (zero when the file leaves it open), the image file (null for a
/// text box), where it sits across the line (0 left, 1 centre, 2 right) and whether it is anchored to its paragraph. The
/// offset, in inches, moves it from there; it is counted from the paper's left edge when <c>FromPage</c> is set.
/// </summary>
/// <remarks>
/// <c>Down</c> is how far down it sits, in inches: from its paragraph, or from the paper's top edge or the top margin,
/// as <c>DownFrom</c> says; <c>DownAlign</c> 1 is the bottom of the page and 2 its middle.
/// </remarks>
public sealed record Wp6Box(double Width, double Height, byte[] Image, int Alignment, bool ParagraphAnchored = false, double Offset = 0, bool FromPage = false,
    double Down = 0, Wp6BoxTop DownFrom = Wp6BoxTop.Paragraph, int DownAlign = 0);

/// <summary>What a box's distance down is measured from.</summary>
public enum Wp6BoxTop
{
    /// <summary>Its paragraph.</summary>
    Paragraph,
    /// <summary>The top edge of the paper.</summary>
    Paper,
    /// <summary>The top margin.</summary>
    Margin,
}

/// <summary>Reads the picture and text boxes of a WordPerfect 6 file, whose images, texts and box styles are kept in the file's prefix packets.</summary>
public sealed class Wp6Pictures
{
    private readonly WP6PrefixData prefixData;

    private Wp6Pictures(WP6PrefixData prefixData) => this.prefixData = prefixData;

    /// <summary>Opens a file. Returns null when its packets cannot be read.</summary>
    public static Wp6Pictures Open(byte[] file)
    {
        try
        {
            var input = new RvngMemoryInputStream(file);
            return WpdHeader.Construct(input, null) is Wp6Header header && header.NumPrefixIndices > 0
                ? new Wp6Pictures(new WP6PrefixData(input, null, header.NumPrefixIndices))
                : null;
        }
        catch (Exception)
        {
            return null;   // damaged packets: the document still opens, without pictures
        }
    }

    /// <summary>Reads a box group (the whole function, from its ID byte). Returns null when it holds neither a picture nor text.</summary>
    public Wp6Box Read(byte[] group)
    {
        if (group.Length < 2) return null;
        try
        {
            var input = new RvngMemoryInputStream(group);
            input.Seek(1, RvngSeek.Set);
            var capture = new Capture(prefixData);
            WP6VariableLengthGroup.constructVariableLengthGroup(input, null, group[0]).parse(capture);
            return capture.Box;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed class Capture(WP6PrefixData prefixData) : WP6Listener
    {
        public Wp6Box Box;
        private double width, height;
        private int alignment;
        private bool anchored, fromPage;
        private double offset;
        private double down;
        private Wp6BoxTop downFrom;
        private int downAlign;

        public void boxOn(byte anchoringType, byte generalPositioningFlags, byte horizontalPositioningFlags, short horizontalOffset, byte leftColumn, byte rightColumn, byte verticalPositioningFlags, short verticalOffset, byte widthFlags, ushort boxWidth, byte heightFlags, ushort boxHeight, byte boxContentType, ushort nativeWidth, ushort nativeHeight, string linkTarget)
        {
            if (boxContentType is not (0x01 or 0x03)) return;
            anchored = anchoringType == 0x01;
            offset = horizontalOffset / 1200.0;
            down = verticalOffset / 1200.0;
            downFrom = (generalPositioningFlags & 0x03) != 0 ? Wp6BoxTop.Paragraph : (verticalPositioningFlags & 0x03) == 0 ? Wp6BoxTop.Paper : Wp6BoxTop.Margin;
            downAlign = downFrom == Wp6BoxTop.Margin ? ((verticalPositioningFlags >> 2) & 0x07) switch { 1 => 1, 2 => 2, _ => 0 } : 0;
            fromPage = (horizontalPositioningFlags & 0x03) == 0;
            alignment = (horizontalPositioningFlags & 0x03) == 0 ? 0 : ((horizontalPositioningFlags >> 2) & 0x07) switch { 2 => 1, 1 => 2, _ => 0 };
            // As libwpd sizes it: a side marked "scale" follows the other one in the image's own proportions.
            const double perInch = 1200;
            double w = boxWidth, h = boxHeight;
            if (nativeWidth != 0 && nativeHeight != 0)
            {
                var scaleWidth = (widthFlags & 0x01) != 0;
                var scaleHeight = (heightFlags & 0x01) != 0;
                if (scaleWidth && scaleHeight) (w, h) = (nativeWidth, nativeHeight);
                else if (scaleWidth) w = h * nativeWidth / nativeHeight;
                else if (scaleHeight) h = w * nativeHeight / nativeWidth;
            }

            (width, height) = (w / perInch, h / perInch);
            if (boxContentType == 0x01) Box = new Wp6Box(width, height, null, alignment, anchored, offset, fromPage, down, downFrom, downAlign);
        }

        public void insertGraphicsData(ushort packetId)
        {
            if (Box is null && prefixData.getPrefixDataPacket(packetId) is WP6GraphicsCachedFileDataPacket data && data.getBinaryObject() is { } image)
                Box = new Wp6Box(width, height, Convert.FromBase64String(image.GetBase64Data()), alignment, anchored, offset, fromPage, down, downFrom, downAlign);
        }

        public void setPrefixData(WP6PrefixData data) { }
        public WP6PrefixDataPacket getPrefixDataPacket(int prefixID) => prefixData.getPrefixDataPacket(prefixID);
        public string getFontNameForPID(int prefixID) => "";
        public void startDocument() { }
        public void startSubDocument() { }
        public void setDate(ushort type, ushort year, byte month, byte day, byte hour, byte minute, byte second, byte dayOfWeek, byte timeZone, byte unused) { }
        public void setExtendedInformation(ushort type, string data) { }
        public void setAlignmentCharacter(uint character) { }
        public void setLeaderCharacter(uint character, byte numSpaces) { }
        public void defineTabStops(bool isRelative, List<WpxTabStop> tabStops, List<bool> usePreWP9LeaderMethods) { }
        public void insertCharacter(uint character) { }
        public void insertTab(byte tabType, double tabPosition) { }
        public void handleLineBreak() { }
        public void insertEOL() { }
        public void insertBreak(byte breakType) { }
        public void lineSpacingChange(double lineSpacing) { }
        public void justificationChange(byte justification) { }
        public void characterColorChange(byte red, byte green, byte blue) { }
        public void characterShadingChange(byte shading) { }
        public void highlightChange(bool isOn, RgbsColor color) { }
        public void fontChange(ushort matchedFontPointSize, ushort fontPID, string fontName) { }
        public void attributeChange(bool isOn, byte attribute) { }
        public void spacingAfterParagraphChange(double spacingRelative, double spacingAbsolute) { }
        public void pageMarginChange(byte side, ushort margin) { }
        public void pageFormChange(ushort length, ushort width, WpxFormOrientation orientation) { }
        public void pageNumberingChange(WpxPageNumberPosition pageNumberPosition, ushort pageNumberFontPointSize, ushort pageNumberFontPID) { }
        public void marginChange(byte side, ushort margin) { }
        public void paragraphMarginChange(byte side, short margin) { }
        public void indentFirstLineChange(short offset) { }
        public void columnChange(WpxTextColumnType columnType, byte numColumns, List<double> columnWidth, List<bool> isFixedWidth) { }
        public void updateOutlineDefinition(ushort outlineHash, byte[] numberingMethods, byte tabBehaviourFlag) { }
        public void paragraphNumberOn(ushort outlineHash, byte level, byte flag) { }
        public void paragraphNumberOff() { }
        public void displayNumberReferenceGroupOn(byte subGroup, byte level) { }
        public void displayNumberReferenceGroupOff(byte subGroup) { }
        public void styleGroupOn(byte subGroup) { }
        public void styleGroupOff(byte subGroup) { }
        public void globalOn(byte systemStyle) { }
        public void globalOff() { }
        public void noteOn(ushort textPID) { }
        public void noteOff(WpxNoteType noteType) { }
        public void headerFooterGroup(byte headerFooterType, byte occurrenceBits, ushort textPID) { }
        public void suppressPageCharacteristics(byte suppressCode) { }
        public void setPageNumber(ushort pageNumber) { }
        public void setPageNumberingType(WpxNumberingType pageNumberingType) { }
        public void endDocument() { }
        public void endSubDocument() { }
        public void defineTable(byte position, ushort leftOffset) { }
        public void addTableColumnDefinition(uint width, uint leftGutter, uint rightGutter, uint attributes, byte alignment) { }
        public void startTable() { }
        public void insertRow(ushort rowHeight, bool isMinimumHeight, bool isHeaderRow) { }
        public void insertCell(byte colSpan, byte rowSpan, byte borderBits, RgbsColor cellFgColor, RgbsColor cellBgColor, RgbsColor cellBorderColor, WpxVerticalAlignment cellVerticalAlignment, bool useCellAttributes, uint cellAttributes) { }
        public void endTable() { }
        public void undoChange(byte undoType, ushort undoLevel) { }
        public void boxOff() { }
        public void insertTextBox(WP6SubDocument subDocument) { }
        public void commentAnnotation(ushort textPID) { }
    }
}

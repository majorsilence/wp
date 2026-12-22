// Ported from libwpd (src/lib/WP5Parser.h, WP5Parser.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// First pass produced by a script, then fixed by hand.
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

#nullable disable
#pragma warning disable
using System.Text;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using static Majorsilence.Wpd.Defs;
using static Majorsilence.Wpd.Cxx;

namespace Majorsilence.Wpd;


internal class WP5Parser : WpxParser
{
    internal WP5Parser(IRvngInputStream input, WpdHeader header, WpdEncryption encryption) : base(input, header, encryption)
    {

    }
    internal static WP5PrefixData getPrefixData(IRvngInputStream input, WpdEncryption encryption)
    {
        return new WP5PrefixData(input, encryption);
    }
    internal void parse(IRvngInputStream input, WpdEncryption encryption, WP5Listener listener)
    {
        listener.startDocument();

        input.Seek(getHeader().DocumentOffset, RvngSeek.Set);



        parseDocument(input, encryption, listener);

        listener.endDocument();
    }
    internal static void parseDocument(IRvngInputStream input, WpdEncryption encryption, WP5Listener listener)
    {
        while (!input.IsEnd)
        {
            byte readVal;
            readVal = Wpx.U8(input, encryption);

            if (readVal == 0 || readVal == 0x7F || readVal == 0xFF)
            {

            }
            else if (readVal >= (byte)0x01 && readVal <= (byte)0x1F)
            {


                switch (readVal)
                {
                case 0x0A:
                    listener.insertEOL();
                    break;
                case 0x0B:
                    listener.insertCharacter((uint) ' ');
                    listener.insertBreak(WPX_SOFT_PAGE_BREAK);
                    break;
                case 0x0C:
                    listener.insertBreak(WPX_PAGE_BREAK);
                    break;
                case 0x0D:
                    listener.insertCharacter((uint) ' ');
                    break;
                default:

                    break;
                }
            }
            else if (readVal >= (byte)0x20 && readVal <= (byte)0x7E)
            {
                listener.insertCharacter(readVal);
            }
            else
            {
                var part = WP5Part.constructPart(input, encryption, readVal);
                if (part != null)
                    part.parse(listener);
            }
        }
    }
    internal override void parse(IRvngTextInterface documentInterface)
    {
        IRvngInputStream input = getInput();
        WpdEncryption encryption = getEncryption();
        List<WpxPageSpan> pageList = new();
        WpxTableList tableList = new();

        try
        {
             WP5PrefixData prefixData = getPrefixData(input, encryption);



            WP5StylesListener stylesListener = new WP5StylesListener(pageList, tableList);
            parse(input, encryption, stylesListener);


            // Consecutive identical page spans become one span covering several pages.
            var previousPage = 0;
            for (var i = 0; i < pageList.Count;)
            {
                if (i != previousPage && pageList[previousPage].SameAs(pageList[i]))
                {
                    pageList[previousPage].setPageSpan(pageList[previousPage].getPageSpan() + pageList[i].getPageSpan());
                    pageList.RemoveAt(i);
                }
                else
                {
                    previousPage = i;
                    ++i;
                }
            }




            WP5ContentListener listener = new WP5ContentListener(pageList, documentInterface);
            listener.setPrefixData(prefixData);





            uint tmpFontNameOffset = 0;
            double tmpFontSize = 12.0;
            string tmpFontName = "Times New Roman";
            bool tmpHasFontsUsedPacket = true;

            if (listener.getGeneralPacketData(15) != null)
            {
                tmpFontSize = ((WP5ListFontsUsedPacket)listener.getGeneralPacketData(15)).getFontSize(0);
                tmpFontNameOffset = ((WP5ListFontsUsedPacket)listener.getGeneralPacketData(15)).getFontNameOffset(0);
            }
            else if (listener.getGeneralPacketData(2) != null)
            {
                tmpFontSize = ((WP5ListFontsUsedPacket)listener.getGeneralPacketData(2)).getFontSize(0);
                tmpFontNameOffset = ((WP5ListFontsUsedPacket)listener.getGeneralPacketData(2)).getFontNameOffset(0);
            }
            else
                tmpHasFontsUsedPacket = false;

            if (tmpHasFontsUsedPacket && (listener.getGeneralPacketData(7)) != null)
                tmpFontName = ((WP5FontNameStringPoolPacket)listener.getGeneralPacketData(7)).getFontName(tmpFontNameOffset);

            listener.setFont(tmpFontName, tmpFontSize);
            listener.setDefaultFont(tmpFontName, tmpFontSize);



            parse(input, encryption, listener);
        }
        catch (WpdFileException)
        {

            throw new WpdFileException();
        }
    }
    internal override void parseSubDocument(IRvngTextInterface documentInterface)
    {
        List<WpxPageSpan> pageList = new();
        WpxTableList tableList = new();

        IRvngInputStream input = getInput();

        try
        {
            WP5StylesListener stylesListener = new WP5StylesListener(pageList, tableList);
            stylesListener.startSubDocument();
            parseDocument(input, null, stylesListener);
            stylesListener.endSubDocument();

            input.Seek(0, RvngSeek.Set);

            WP5ContentListener listener = new WP5ContentListener(pageList, documentInterface);
            listener.startSubDocument();
            parseDocument(input, null, listener);
            listener.endSubDocument();
        }
        catch (WpdFileException)
        {

            throw new WpdFileException();
        }
    }
}


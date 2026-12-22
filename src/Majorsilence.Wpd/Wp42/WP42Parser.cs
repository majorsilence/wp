// Ported from libwpd (src/lib/WP42Parser.h, WP42Parser.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP42Parser : WpxParser
{
    internal WP42Parser(IRvngInputStream input, WpdEncryption encryption) : base(input, null, encryption)
    {

    }
    internal static void parse(IRvngInputStream input, WpdEncryption encryption, WP42Listener listener)
    {
        listener.startDocument();

        input.Seek(0, RvngSeek.Set);



        parseDocument(input, encryption, listener);

        listener.endDocument();
    }
    internal static void parseDocument(IRvngInputStream input, WpdEncryption encryption, WP42Listener listener)
    {
        while (!input.IsEnd)
        {
            byte readVal;
            readVal = Wpx.U8(input, encryption);

            if (readVal < (byte)0x20)
            {


                switch (readVal)
                {
                case 0x09:
                    listener.insertTab(0, 0.0);
                    break;
                case 0x0A:
                    listener.insertEOL();
                    break;
                case 0x0B:
                    listener.insertBreak(WPX_SOFT_PAGE_BREAK);
                    break;
                case 0x0C:
                    listener.insertBreak(WPX_PAGE_BREAK);
                    break;
                case 0x0D:
                    listener.insertCharacter(' ');
                    break;
                default:

                    break;
                }
            }
            else if (readVal >= (byte)0x20 && readVal <= (byte)0x7F)
            {



                listener.insertCharacter(readVal);
            }
            else if (readVal >= (byte)0x80 && readVal <= (byte)0xBF)
            {



                switch (readVal)
                {
                case 0x92:
                    listener.attributeChange(true, WP42_ATTRIBUTE_STRIKE_OUT);
                    break;
                case 0x93:
                    listener.attributeChange(false, WP42_ATTRIBUTE_STRIKE_OUT);
                    break;
                case 0x94:
                    listener.attributeChange(true, WP42_ATTRIBUTE_UNDERLINE);
                    break;
                case 0x95:
                    listener.attributeChange(false, WP42_ATTRIBUTE_UNDERLINE);
                    break;

                case 0x90:
                    listener.attributeChange(true, WP42_ATTRIBUTE_REDLINE);
                    break;
                case 0x91:
                    listener.attributeChange(false, WP42_ATTRIBUTE_REDLINE);
                    break;

                case 0x9C:
                    listener.attributeChange(false, WP42_ATTRIBUTE_BOLD);
                    break;
                case 0x9D:
                    listener.attributeChange(true, WP42_ATTRIBUTE_BOLD);
                    break;

                case 0xB2:
                    listener.attributeChange(true, WP42_ATTRIBUTE_ITALICS);
                    break;
                case 0xB3:
                    listener.attributeChange(false, WP42_ATTRIBUTE_ITALICS);
                    break;
                case 0xB4:
                    listener.attributeChange(true, WP42_ATTRIBUTE_SHADOW);
                    break;
                case 0xB5:
                    listener.attributeChange(false, WP42_ATTRIBUTE_SHADOW);
                    break;

                default:

                    break;
                }
            }
            else if (readVal >= (byte)0xC0 && readVal <= (byte)0xFE)
            {
                var part = WP42Part.constructPart(input, encryption, readVal);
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

        try
        {


            WP42StylesListener stylesListener = new WP42StylesListener(pageList);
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




            WP42ContentListener listener = new WP42ContentListener(pageList, documentInterface);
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

        IRvngInputStream input = getInput();

        try
        {
            WP42StylesListener stylesListener = new WP42StylesListener(pageList);
            stylesListener.startSubDocument();
            parseDocument(input, null, stylesListener);
            stylesListener.endSubDocument();

            WP42ContentListener listener = new WP42ContentListener(pageList, documentInterface);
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


// Ported from libwpd (src/lib/WP3Parser.h, WP3Parser.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2004 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP3Parser : WpxParser
{
    internal WP3Parser(IRvngInputStream input, WpdHeader header, WpdEncryption encryption) : base(input, header, encryption)
    {

    }
    internal WP3ResourceFork getResourceFork(IRvngInputStream input, WpdEncryption encryption)
    {
        if (getHeader() == null || getHeader().DocumentOffset <= 0x10)
        {

            return null;
        }

        return new WP3ResourceFork(input, encryption);
    }
    internal void parse(IRvngInputStream input, WpdEncryption encryption, WP3Listener listener)
    {
        listener.startDocument();

        input.Seek(getHeader().DocumentOffset, RvngSeek.Set);



        parseDocument(input, encryption, listener);

        listener.endDocument();
    }
    internal static void parseDocument(IRvngInputStream input, WpdEncryption encryption, WP3Listener listener)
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

            }
            else if (readVal >= (byte)0x20 && readVal <= (byte)0x7E)
            {
                listener.insertCharacter(readVal);
            }
            else
            {
                var part = WP3Part.constructPart(input, encryption, readVal);
                if (part != null)
                    part.parse(listener);
            }
        }
    }
    internal override void parse(IRvngTextInterface textInterface)
    {
        IRvngInputStream input = getInput();
        WpdEncryption encryption = getEncryption();
        List<WpxPageSpan> pageList = new();
        WpxTableList tableList = new();

        try
        {
             WP3ResourceFork resourceFork = getResourceFork(input, encryption);



            WP3StylesListener stylesListener = new WP3StylesListener(pageList, tableList);
            stylesListener.setResourceFork(resourceFork);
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




            WP3ContentListener listener = new WP3ContentListener(pageList, textInterface);
            listener.setResourceFork(resourceFork);
            parse(input, encryption, listener);
        }
        catch (WpdFileException)
        {

            throw new WpdFileException();
        }
    }
    internal override void parseSubDocument(IRvngTextInterface textInterface)
    {
        List<WpxPageSpan> pageList = new();
        WpxTableList tableList = new();

        IRvngInputStream input = getInput();

        try
        {
            WP3StylesListener stylesListener = new WP3StylesListener(pageList, tableList);
            stylesListener.startSubDocument();
            parseDocument(input, null, stylesListener);
            stylesListener.endSubDocument();

            input.Seek(0, RvngSeek.Set);

            WP3ContentListener listener = new WP3ContentListener(pageList, textInterface);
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


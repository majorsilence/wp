// Ported from libwpd (src/lib/WP6Parser.h, WP6Parser.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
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


internal class WP6Parser : WpxParser
{
    internal WP6Parser(IRvngInputStream input, WpdHeader header, WpdEncryption encryption) : base(input, header, encryption)
    {

    }
    internal WP6PrefixData getPrefixData(IRvngInputStream input, WpdEncryption encryption)
    {
        WP6PrefixData prefixData = null;
        try
        {
            prefixData = new WP6PrefixData(input, encryption, ((Wp6Header)getHeader()).NumPrefixIndices);
            return prefixData;
        }
        catch (WpdFileException)
        {



            throw new WpdFileException();
        }
        catch (Exception)
        {



            return null;
        }
    }
    internal void parse(IRvngInputStream input, WpdEncryption encryption, WP6Listener listener)
    {
        listener.startDocument();

        input.Seek(getHeader().DocumentOffset, RvngSeek.Set);



        parseDocument(input, encryption, listener);

        listener.endDocument();
    }
    internal static void parseDocument(IRvngInputStream input, WpdEncryption encryption, WP6Listener listener)
    {
        while (!input.IsEnd)
        {
            byte readVal;
            readVal = Wpx.U8(input, encryption);

            if (readVal == (byte)0x00)
            {

            }
            else if (readVal <= (byte)0x20)
            {
                listener.insertCharacter(extendedInternationalCharacterMap[(readVal-1)]);
            }
            else if (readVal >= (byte)0x21 && readVal <= (byte)0x7F)
            {

                listener.insertCharacter((uint)readVal);
            }
            else
            {
                var part = WP6Part.constructPart(input, encryption, readVal);
                if (part != null)
                    part.parse(listener);
            }
        }
    }
    internal static void parsePacket(WP6PrefixData prefixData, int type, WP6Listener listener)
    {
        if (prefixData == null)
            return;

        var packets = prefixData.getPrefixDataPacketsOfType(type);
        if (packets.Count != 0)
            packets[0].parse(listener);
    }
    internal static void parsePackets(WP6PrefixData prefixData, int type, WP6Listener listener)
    {
        if (prefixData == null)
            return;

        foreach (var packet in prefixData.getPrefixDataPacketsOfType(type))
            packet.parse(listener);
    }
    internal override void parse(IRvngTextInterface documentInterface)
    {
        List<WpxPageSpan> pageList = new();
        WpxTableList tableList = new();

        IRvngInputStream input = getInput();
        WpdEncryption encryption = getEncryption();

        WP6PrefixData prefixData = getPrefixData(input, encryption);



        WP6StylesListener stylesListener = new WP6StylesListener(pageList, tableList);
        stylesListener.setPrefixData(prefixData);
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

        WP6ContentListener listener = new WP6ContentListener(pageList, tableList, documentInterface);
        listener.setPrefixData(prefixData);



        parsePacket(prefixData, WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY, listener);
        parsePacket(prefixData, WP6_INDEX_HEADER_INITIAL_FONT, listener);
        parsePackets(prefixData, WP6_INDEX_HEADER_OUTLINE_STYLE, listener);

        parse(input, encryption, listener);
    }
    internal override void parseSubDocument(IRvngTextInterface documentInterface)
    {
        List<WpxPageSpan> pageList = new();
        WpxTableList tableList = new();

        IRvngInputStream input = getInput();

        try
        {
            WP6StylesListener stylesListener = new WP6StylesListener(pageList, tableList);
            stylesListener.startSubDocument();
            parseDocument(input, null, stylesListener);
            stylesListener.endSubDocument();

            input.Seek(0, RvngSeek.Set);

            WP6ContentListener listener = new WP6ContentListener(pageList, tableList, documentInterface);
            listener.startSubDocument();
            parseDocument(input, null, listener);
            listener.endSubDocument();
        }
        catch (WpdFileException)
        {

            throw new WpdFileException();
        }
    }
    internal static readonly ushort[] extendedInternationalCharacterMap = {
	229, 
	197, 
	230, 
	198, 
	228, 
	196, 
	225, 
	224, 
	226, 
	227, 
	195, 
	231, 
	199, 
	235, 
	233, 
	201, 
	232, 
	234, 
	237, 
	241, 
	209, 
	248, 
	216, 
	245, 
	213, 
	246, 
	214, 
	252, 
	220, 
	250, 
	249, 
	223 
};
}


// Ported from libwpd (src/lib/WP3ResourceFork.h, WP3ResourceFork.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2005 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP3ResourceFork
{
    internal Dictionary<uint, List<WP3Resource>> m_resourcesByType = new();
    internal WP3ResourceFork(IRvngInputStream input, WpdEncryption encryption)
    {
        input.Seek(16, RvngSeek.Set);
        uint dataOffset = Wpx.U32(input, encryption, true);
        uint mapOffset = Wpx.U32(input, encryption, true);

        Wpx.U32(input, encryption, true);

        Wpx.U32(input, encryption, true);

        input.Seek(40+mapOffset, RvngSeek.Set);

        uint typeOffset = Wpx.U16(input, encryption, true);
        uint nameListOffset = Wpx.U16(input, encryption, true);

        input.Seek(16+typeOffset+mapOffset, RvngSeek.Set);
        var resourceTypesNumber = (ushort)(1 + Wpx.U16(input, encryption, true));
         ulong maxResourceTypes = Wpx.RemainingLength(input) / 8;
        if (resourceTypesNumber > maxResourceTypes)
            resourceTypesNumber = (ushort)maxResourceTypes;

        for (uint i=0; i < resourceTypesNumber; i++)
        {
            uint resourceType = Wpx.U32(input,encryption, true);
            uint resourcesNumber = (uint)(1+Wpx.U16(input, encryption, true));
            uint referenceListOffset = 16+typeOffset+mapOffset+Wpx.U16(input, encryption, true);
            int position = (int)(input.Tell());
            input.Seek(referenceListOffset, RvngSeek.Set);
             ulong maxResources = Wpx.RemainingLength(input) / 12;
            if (resourcesNumber > maxResources)
                resourcesNumber = (uint)maxResources;
            for (uint j=0; j < resourcesNumber; j++)
            {
                uint resourceReferenceID = Wpx.U16(input, encryption, true);
                ushort resourceNameOffset = Wpx.U16(input, encryption, true);
                string resourceName = "";
                if (resourceNameOffset != 0xffff)
                {
                    int position2 = (int)(input.Tell());
                    input.Seek(16+mapOffset+nameListOffset+resourceNameOffset, RvngSeek.Set);
                    resourceName = Wpx.ReadPascalString(input, encryption);
                    input.Seek(position2, RvngSeek.Set);
                }
                byte resourceAttributes = Wpx.U8(input, encryption);
                var offsetToData = (uint)((uint)Wpx.U8(input, encryption) << 16);
                offsetToData |= Wpx.U16(input, encryption, true);
                offsetToData += 16+dataOffset;
                int position3 = (int)(input.Tell());
                input.Seek(offsetToData, RvngSeek.Set);
                uint resourceDataSize = Wpx.U32(input, encryption, true);
                 ulong remainingLength = Wpx.RemainingLength(input);
                if (resourceDataSize > remainingLength)
                    resourceDataSize = (uint)remainingLength;

                long oldEncryptionOffset = 0;
                byte oldEncryptionMaskBase = 0;
                if (encryption != null)
                {
                    oldEncryptionOffset = encryption.EncryptionStartOffset;
                    oldEncryptionMaskBase = encryption.EncryptionMaskBase;

                    if (resourceType == 0x57424f58  || resourceType == 0x50494354 )
                    {
                        encryption.EncryptionStartOffset = input.Tell();
                        encryption.EncryptionMaskBase = 0;
                    }
                }

                var resourceBytes = new List<byte>();
                for (ulong k = 0; k < (ulong)resourceDataSize && !input.IsEnd; k++)
                    resourceBytes.Add(Wpx.U8(input, encryption));
                var resourceData = new RvngBinaryData(resourceBytes.ToArray());

                if (encryption != null)
                {
                    encryption.EncryptionStartOffset = oldEncryptionOffset;
                    encryption.EncryptionMaskBase = oldEncryptionMaskBase;
                }

                input.Seek(position3, RvngSeek.Set);
                var resource = new WP3Resource(resourceType, resourceReferenceID, resourceName, resourceAttributes, resourceData);
                if (!m_resourcesByType.TryGetValue(resourceType, out var sameType))
                    m_resourcesByType[resourceType] = sameType = new List<WP3Resource>();
                sameType.Add(resource);

                input.Seek(4, RvngSeek.Current);
            }
            input.Seek(position, RvngSeek.Set);
        }
    }
    internal WP3Resource getResource(uint type, uint ID)
    {
        if (m_resourcesByType.TryGetValue(type, out var resources))
            foreach (var resource in resources)
                if (resource.getResourceReferenceID() == ID)
                    return resource;

        return null;
    }
}


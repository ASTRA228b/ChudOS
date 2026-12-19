// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
//
// This file is part of ChudOS.
// ChudOS is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License version 3,
// as published by the Free Software Foundation.
//
// ChudOS is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with ChudOS. If not, see <https://www.gnu.org/licenses/>.

namespace ChudOS.Stuff;

internal static class Constantss
{
    public const string GUID = "ChudOS.Menu";
    public const string Name = "ChudOS";
    public const string Version = "0.1.7";
#if CHUDOS_PUBLIC_RELEASE
    public const string Build = Version;
    public const string DisplayVersion = Version;
#else
    public const string Build = "0.1.7-preview";
    public const string DisplayVersion = "0.1.7 Preview";
#endif
    public const string ObjectName = "ChudOS Runtime";
    public const string INFORMATION = "ChudOS by Astra";
}

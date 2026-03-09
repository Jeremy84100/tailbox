global using System;
global using System.Linq;
global using System.Collections.Generic;

namespace Tailbox.Compiler
{
    public static class Preflight
    {
        // Minimal CSS reset strictly adapted for s&box UI engine
        public static string GetCss() => @"/*
! Tailboxcss v3.4.1 (s&box optimized preflight)
*/
* {
  border-width: 0px;
  border: 0px solid #e5e7eb;
  border-color: #e5e7eb;
}
body {
  margin: 0px;
}
h1, h2, h3, h4, h5, h6 {
  font-size: 100%;
  font-weight: normal;
  margin: 0px;
}
button, input, select, textarea {
  font-size: 100%;
  margin: 0px;
  padding: 0px;
  background-color: transparent;
}
[hidden] {
  display: none;
}";
    }
}

import { Text, type TextStyle } from 'react-native';

/** A Material Symbols Outlined glyph, the icon font the web SPA uses; `name` is the ligature (`pets`, `favorite`, ...). */
export function Icon({ name, color, size = 24 }: { name: string; color?: TextStyle['color']; size?: number }) {
  return (
    <Text
      accessibilityElementsHidden
      importantForAccessibility="no"
      style={{ fontFamily: 'Material Symbols Outlined', fontSize: size, lineHeight: size, color }}
    >
      {name}
    </Text>
  );
}

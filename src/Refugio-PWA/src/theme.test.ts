import tailwind from '../../Refugio.Web/ClientApp/tailwind.config.js';
import { colors, radius, spacing, typography } from './theme';

type FontSize = [string, { lineHeight: string; fontWeight: string }];
const web = tailwind.theme!.extend as {
  colors: Record<string, string>;
  spacing: Record<string, string>;
  borderRadius: Record<string, string>;
  fontFamily: Record<string, string[]>;
  fontSize: Record<string, FontSize>;
};
const camel = (token: string) => token.replace(/-(\w)/g, (_, c: string) => c.toUpperCase());
const px = (css: string) => parseFloat(css) * (css.endsWith('rem') ? 16 : 1);

test('colors match the web MD3 tokens', () => {
  const expected = Object.fromEntries(Object.entries(web.colors).map(([k, v]) => [camel(k), v]));
  expect(colors).toEqual(expected);
});

test('spacing matches the web', () => {
  const expected = Object.fromEntries(Object.entries(web.spacing).map(([k, v]) => [camel(k), px(v)]));
  expect(spacing).toEqual(expected);
});

test('radius matches the web', () => {
  const expected = Object.fromEntries(Object.entries(web.borderRadius).map(([k, v]) => [k === 'DEFAULT' ? 'default' : k, px(v)]));
  expect(radius).toEqual(expected);
});

test('typography matches the web', () => {
  const expected = Object.fromEntries(Object.entries(web.fontSize).map(([k, [size, rest]]) => [camel(k), {
    fontFamily: web.fontFamily[k][0],
    fontSize: px(size),
    lineHeight: px(rest.lineHeight),
    fontWeight: rest.fontWeight,
  }]));
  expect(typography).toEqual(expected);
});

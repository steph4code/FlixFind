import type { Preview } from '@storybook/react-vite'
import '../src/index.css'
import '../src/lib/i18n'

const preview: Preview = {
  tags: ['autodocs'],
  parameters: {
    layout: 'centered',
    // FlixFind is dark only, so there is a single "ink" background and no toggle.
    backgrounds: {
      options: { ink: { name: 'ink', value: '#17163a' } },
    },
    controls: {
      matchers: { color: /(background|color)$/i, date: /Date$/i },
    },
    a11y: { test: 'todo' },
  },
  initialGlobals: {
    backgrounds: { value: 'ink' },
  },
}

export default preview

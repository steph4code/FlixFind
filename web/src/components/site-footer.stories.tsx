import type { Meta, StoryObj } from '@storybook/react-vite'
import { SiteFooter } from './site-footer'

const meta = {
  title: 'Components/SiteFooter',
  component: SiteFooter,
} satisfies Meta<typeof SiteFooter>

export default meta

export const Default: StoryObj<typeof meta> = {}

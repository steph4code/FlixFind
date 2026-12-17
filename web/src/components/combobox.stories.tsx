import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { Combobox, type ComboboxOption } from '@/components/combobox'

const all: ComboboxOption[] = [
  {
    value: '1',
    label: 'The Bear',
    description: 'Series · United States · 2022',
  },
  { value: '2', label: 'The Bureau', description: 'Series · France · 2015' },
  {
    value: '3',
    label: 'The Boys',
    description: 'Series · United States · 2019',
  },
]

const meta = {
  title: 'Components/Combobox',
  component: Combobox,
  args: {
    'aria-label': 'Search for one more',
    placeholder: 'Search by name',
    query: 'the b',
    onQueryChange: () => {},
    options: all,
    onSelect: () => {},
    actionLabel: 'Add',
    emptyText: 'No matches',
  },
  parameters: { layout: 'padded' },
} satisfies Meta<typeof Combobox>

export default meta
type Story = StoryObj<typeof meta>

export const WithMatches: Story = {}
export const NoMatches: Story = { args: { query: 'zzz', options: [] } }
export const Empty: Story = { args: { query: '', options: [] } }

export const Interactive: Story = {
  render: (args) => {
    const [query, setQuery] = useState('')
    const matches = query.trim()
      ? all.filter((o) => o.label.toLowerCase().includes(query.toLowerCase()))
      : []
    return (
      <Combobox
        {...args}
        query={query}
        onQueryChange={setQuery}
        options={matches}
      />
    )
  },
}

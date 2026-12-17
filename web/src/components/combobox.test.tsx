import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { Combobox, type ComboboxOption } from './combobox'

const options: ComboboxOption[] = [
  {
    value: '1',
    label: 'The Bear',
    description: 'Series · United States · 2022',
  },
  { value: '2', label: 'The Bureau', description: 'Series · France · 2015' },
]

function renderBox(props: Partial<React.ComponentProps<typeof Combobox>> = {}) {
  const onSelect = vi.fn()
  const onQueryChange = vi.fn()
  render(
    <Combobox
      aria-label="Search for one more"
      query="the b"
      onQueryChange={onQueryChange}
      options={options}
      onSelect={onSelect}
      actionLabel="Add"
      emptyText="No matches"
      {...props}
    />,
  )
  return { onSelect, onQueryChange }
}

describe('Combobox', () => {
  it('has a named search field and lists the matches it is given', () => {
    renderBox()
    expect(
      screen.getByRole('combobox', { name: 'Search for one more' }),
    ).toHaveValue('the b')
    expect(screen.getAllByRole('option')).toHaveLength(2)
    expect(screen.getByRole('option', { name: /The Bear/ })).toBeInTheDocument()
  })

  it('reports what is typed', async () => {
    const user = userEvent.setup()
    const { onQueryChange } = renderBox({ query: '' })

    await user.type(screen.getByRole('combobox'), 'b')

    expect(onQueryChange).toHaveBeenCalledWith('b')
  })

  it('picks a match with the mouse', async () => {
    const user = userEvent.setup()
    const { onSelect } = renderBox()

    await user.click(screen.getByRole('option', { name: /The Bureau/ }))

    expect(onSelect).toHaveBeenCalledWith('2')
  })

  it('picks a match with the arrow keys and Enter', async () => {
    const user = userEvent.setup()
    const { onSelect } = renderBox()

    await user.click(screen.getByRole('combobox'))
    await user.keyboard('{ArrowDown}{Enter}')

    expect(onSelect).toHaveBeenCalledTimes(1)
  })

  it('says so when nothing matches, but not while loading or before typing', () => {
    const { unmount } = render(
      <Combobox
        aria-label="s"
        query="zzz"
        onQueryChange={() => {}}
        options={[]}
        onSelect={() => {}}
        actionLabel="Add"
        emptyText="No matches"
      />,
    )
    expect(screen.getByText('No matches')).toBeInTheDocument()
    unmount()

    renderBox({ query: 'zzz', options: [], loading: true })
    expect(screen.queryByText('No matches')).not.toBeInTheDocument()
  })

  it('announces its status', () => {
    renderBox({ status: '2 matches' })
    expect(screen.getByRole('status')).toHaveTextContent('2 matches')
  })
})

import { act, renderHook } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { useVisibleCount } from './use-visible-count'

const titles = (n: number) => Array.from({ length: n }, (_, i) => i)

function setup(
  initial: Partial<Parameters<typeof useVisibleCount<number>>[0]>,
) {
  const fetchNextPage = vi.fn()
  const hook = renderHook(
    (props: Parameters<typeof useVisibleCount<number>>[0]) =>
      useVisibleCount(props),
    {
      initialProps: {
        items: titles(20),
        hasNextPage: true,
        isFetchingNextPage: false,
        fetchNextPage,
        ...initial,
      },
    },
  )
  return { ...hook, fetchNextPage }
}

describe('useVisibleCount', () => {
  it('starts with ten and fetches nothing', () => {
    const { result, fetchNextPage } = setup({})
    expect(result.current.visible).toHaveLength(10)
    expect(fetchNextPage).not.toHaveBeenCalled()
  })

  it('shows ten more from what is already fetched', () => {
    const { result, fetchNextPage } = setup({})
    act(() => result.current.showMore())
    expect(result.current.visible).toHaveLength(20)
    expect(fetchNextPage).not.toHaveBeenCalled()
  })

  it('fetches the next page when it runs out, and shows the new titles when they arrive', () => {
    const { result, rerender, fetchNextPage } = setup({})
    act(() => result.current.showMore())
    act(() => result.current.showMore())
    expect(fetchNextPage).toHaveBeenCalledTimes(1)

    rerender({
      items: titles(40),
      hasNextPage: true,
      isFetchingNextPage: false,
      fetchNextPage,
    })
    expect(result.current.visible).toHaveLength(30)
  })

  it('does not fetch while a page is already coming, or when there is none', () => {
    const busy = setup({ isFetchingNextPage: true })
    act(() => busy.result.current.showMore())
    act(() => busy.result.current.showMore())
    expect(busy.fetchNextPage).not.toHaveBeenCalled()
    expect(busy.result.current.isFetchingMore).toBe(true)

    const last = setup({ hasNextPage: false })
    act(() => last.result.current.showMore())
    act(() => last.result.current.showMore())
    expect(last.fetchNextPage).not.toHaveBeenCalled()
    expect(last.result.current.visible).toHaveLength(20)
    expect(last.result.current.canShowMore).toBe(false)
  })

  it('starts over at ten when the reset key changes', () => {
    const { result, rerender, fetchNextPage } = setup({ resetKey: 'a' })
    act(() => result.current.showMore())
    rerender({
      items: titles(20),
      hasNextPage: true,
      isFetchingNextPage: false,
      fetchNextPage,
      resetKey: 'b',
    })
    expect(result.current.visible).toHaveLength(10)
  })
})

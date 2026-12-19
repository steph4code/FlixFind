import type { ReactNode } from 'react'
import { Plus } from 'lucide-react'
import {
  Command,
  CommandEmpty,
  CommandInput,
  CommandItem,
  CommandList,
} from '@/components/shadcn/command'
import { cn } from '@/lib/utils'

export type ComboboxOption = {
  value: string
  /** Already translated or a title name. The option's name. */
  label: string
  /** A second line, such as "Series · United States · 2022". */
  description?: string
  /** Something before the text, such as a poster thumbnail. Decorative. */
  leading?: ReactNode
}

type ComboboxProps = {
  /** Names the input. Show a visible label next to it too and pass the same text here. */
  'aria-label': string
  placeholder?: string
  /** The input's id, so a visible `<label htmlFor>` can name it. */
  inputId?: string
  query: string
  onQueryChange: (query: string) => void
  /** The matches for `query`. The caller fetches and filters them; the combobox shows them as they are. */
  options: readonly ComboboxOption[]
  onSelect: (value: string) => void
  /** The label of the add button drawn on each option, such as "Add". */
  actionLabel: string
  /** Shown instead of the list when `query` has text but nothing matches. */
  emptyText: string
  /** Announced to screen readers as it changes, such as "3 matches". Already translated. */
  status?: string
  /** How many characters `query` needs before "nothing found" can show. Default 1. */
  minQueryLength?: number
  /** Set while the matches are loading, so "nothing found" is not shown too early. */
  loading?: boolean
  disabled?: boolean
  className?: string
}

/**
 * A search box with its matches listed right under it (not in a popover). Arrow keys move through the matches and
 * Enter picks one, like any combobox. Matching is not done here: the caller passes in what matched.
 */
export function Combobox({
  'aria-label': ariaLabel,
  placeholder,
  inputId,
  query,
  onQueryChange,
  options,
  onSelect,
  actionLabel,
  emptyText,
  status,
  minQueryLength = 1,
  loading,
  disabled,
  className,
}: ComboboxProps) {
  const hasQuery = query.trim().length >= minQueryLength

  return (
    <Command
      shouldFilter={false}
      label={ariaLabel}
      className={cn(
        'h-auto gap-3 overflow-visible bg-transparent',
        // The search field: a pill like the other search fields, with the icon in the field.
        '**:data-[slot=command-input-wrapper]:h-cta **:data-[slot=command-input-wrapper]:rounded-full **:data-[slot=command-input-wrapper]:border-[1.5px] **:data-[slot=command-input-wrapper]:border-marigold **:data-[slot=command-input-wrapper]:bg-ink-deep **:data-[slot=command-input-wrapper]:px-4',
        '**:data-[slot=command-input]:text-base **:data-[slot=command-input]:text-white **:data-[slot=command-input]:placeholder:text-haze',
        // The matches: one row each, side by side when there is room.
        '[&_[cmdk-list-sizer]]:grid [&_[cmdk-list-sizer]]:gap-2 sm:[&_[cmdk-list-sizer]]:grid-cols-2 lg:[&_[cmdk-list-sizer]]:grid-cols-3',
        className,
      )}
    >
      <CommandInput
        id={inputId}
        aria-label={ariaLabel}
        placeholder={placeholder}
        value={query}
        onValueChange={onQueryChange}
        disabled={disabled}
      />
      <p role="status" className="sr-only">
        {status}
      </p>
      <CommandList className="max-h-none overflow-visible">
        {hasQuery && !loading && options.length === 0 ? (
          <CommandEmpty className="py-2 text-left text-sm text-haze">
            {emptyText}
          </CommandEmpty>
        ) : null}
        {options.map((option) => (
          <CommandItem
            key={option.value}
            value={option.value}
            onSelect={onSelect}
            disabled={disabled}
            className="min-h-touch gap-3 rounded-field bg-ink-deep px-3 py-2 text-white data-[selected=true]:bg-ink-selected data-[selected=true]:text-white"
          >
            {option.leading ? (
              <span aria-hidden="true">{option.leading}</span>
            ) : null}
            <span className="flex min-w-0 flex-1 flex-col">
              <span className="truncate font-semibold">{option.label}</span>
              {option.description ? (
                <span className="truncate text-xs font-normal text-haze">
                  {option.description}
                </span>
              ) : null}
            </span>
            <span
              aria-hidden="true"
              className="inline-flex h-9 shrink-0 items-center gap-1 rounded-full border-[1.5px] border-marigold px-3 text-sm font-semibold text-marigold"
            >
              <Plus className="size-4" />
              {actionLabel}
            </span>
          </CommandItem>
        ))}
      </CommandList>
    </Command>
  )
}

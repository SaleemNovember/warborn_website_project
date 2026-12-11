import { useCallback, useEffect, useReducer, useRef, useState } from "react"

const queryReducer = (state, action) => {
    switch (action.type) {
        case "start":
            return { ...state, error: null, loading: true }
        case "success":
            return { data: action.data, error: null, loading: false }
        case "error":
            return { ...state, error: action.error, loading: false }
        default:
            return state
    }
}

export const useApiQuery = (queryFn, {
    deps = [],
    enabled = true,
    initialData = null,
} = {}) => {
    const queryRef = useRef(queryFn)
    const depsKey = JSON.stringify(deps)
    const [state, dispatch] = useReducer(queryReducer, {
        data: initialData,
        error: null,
        loading: enabled,
    })
    const [reloadToken, setReloadToken] = useState(0)

    useEffect(() => {
        queryRef.current = queryFn
    }, [queryFn])

    useEffect(() => {
        if (!enabled) return undefined

        const controller = new AbortController()
        let active = true

        dispatch({ type: "start" })

        queryRef.current({ signal: controller.signal })
            .then((data) => {
                if (!active) return

                dispatch({ type: "success", data })
            })
            .catch((error) => {
                if (!active || controller.signal.aborted) return

                dispatch({ type: "error", error })
            })

        return () => {
            active = false
            controller.abort()
        }
    }, [depsKey, enabled, reloadToken])

    const refetch = useCallback(() => {
        setReloadToken((token) => token + 1)
    }, [])

    return {
        data: state.data,
        error: state.error,
        loading: enabled && state.loading,
        refetch,
    }
}

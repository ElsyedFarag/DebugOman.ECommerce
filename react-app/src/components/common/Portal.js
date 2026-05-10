import { useEffect, useRef, useState } from "react";
import ReactDOM from "react-dom";

const Portal = ({ children, selector = "portal-root" }) => {
  const [mounted, setMounted] = useState(false);
  const [portalElement, setPortalElement] = useState(null);
  const ref = useRef(null);

  useEffect(() => {
    let element = document.getElementById(selector);
    if (!element) {
      const portalRoot = document.createElement("div");
      portalRoot.setAttribute("id", selector);
      document.body.appendChild(portalRoot);
      element = portalRoot;
    }
    ref.current = element;
    setPortalElement(element);
    setMounted(true);

    return () => {
      setMounted(false);
      // Don't remove the portal root as it might be used by other components
    };
  }, [selector]);

  return mounted && portalElement
    ? ReactDOM.createPortal(children, portalElement)
    : null;
};

export default Portal;